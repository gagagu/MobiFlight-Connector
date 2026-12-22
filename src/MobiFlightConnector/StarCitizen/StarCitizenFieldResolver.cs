using Google.Protobuf;
using Google.Protobuf.Reflection;
using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace MobiFlight.StarCitizen
{
    /// <summary>
    /// Reads values out of a Star Citizen telemetry frame by field path.
    /// </summary>
    /// <remarks>
    /// The resolver works on the protobuf descriptors of the frame, not on the generated
    /// properties. It therefore needs no change when a game release adds fields to the schema:
    /// recompiling against the new proto files is enough.
    ///
    /// Path syntax, using the field names of the proto files:
    /// <list type="bullet">
    /// <item>"vehicle.state.flight.instruments.speed" - a value inside nested messages</item>
    /// <item>"vehicle.state.shields.faces[1]" - one entry of a repeated field, zero-based</item>
    /// <item>"weapons.weapons[0].ready_to_fire" - a value inside an entry of a repeated message</item>
    /// <item>"weapons.weapons" - a repeated field without index reads the number of entries</item>
    /// <item>"vehicle" - a path that ends at a message reads 1 if the game sends it, otherwise 0</item>
    /// </list>
    ///
    /// Numbers read as double, booleans as 1 or 0, enums as their number, text as string.
    /// Parts of the frame the game currently does not send (e.g. "vehicle" while on foot)
    /// read as 0 or as an empty string, so a display falls back to a defined state.
    /// </remarks>
    public class StarCitizenFieldResolver
    {
        // The schema has no recursive messages. The limit only protects the
        // field list against a future schema that does.
        private const int MaxDepth = 12;

        private sealed class Step
        {
            public FieldDescriptor Field;
            public int? Index;
        }

        private sealed class CompiledPath
        {
            public Step[] Steps;
            public bool IsString;
        }

        // Invalid paths are remembered too, so each path is parsed only once.
        private static readonly CompiledPath Invalid = new CompiledPath();

        private readonly MessageDescriptor root;
        private readonly ConcurrentDictionary<string, CompiledPath> compiledPaths = new ConcurrentDictionary<string, CompiledPath>();

        public StarCitizenFieldResolver(MessageDescriptor root)
        {
            this.root = root ?? throw new ArgumentNullException(nameof(root));
        }

        /// <summary>
        /// Whether the path names a value of the telemetry schema.
        /// </summary>
        public bool IsValidPath(string path)
        {
            return !ReferenceEquals(Compile(path), Invalid);
        }

        /// <summary>
        /// Reads the value at the path from the frame.
        /// </summary>
        /// <returns>
        /// A double or a string. Null only if the path is not valid for the schema.
        /// A null frame reads as the default of the value (0 or an empty string).
        /// </returns>
        public object Read(IMessage frame, string path)
        {
            var compiledPath = Compile(path);
            if (ReferenceEquals(compiledPath, Invalid)) return null;

            var steps = compiledPath.Steps;
            IMessage current = frame;

            for (var i = 0; i < steps.Length; i++)
            {
                if (current == null) return DefaultValue(compiledPath);

                var step = steps[i];
                var value = step.Field.Accessor.GetValue(current);

                if (step.Field.IsRepeated)
                {
                    var list = value as IList;
                    if (!step.Index.HasValue) return (double)(list?.Count ?? 0);
                    if (list == null || step.Index.Value >= list.Count) return DefaultValue(compiledPath);
                    value = list[step.Index.Value];
                }

                if (i == steps.Length - 1) return ConvertValue(value, step.Field);

                current = value as IMessage;
            }

            return DefaultValue(compiledPath);
        }

        /// <summary>
        /// Lists every value the schema offers, in the order of the proto files.
        /// </summary>
        public IList<StarCitizenFieldDefinition> ListFields()
        {
            var result = new List<StarCitizenFieldDefinition>();
            CollectFields(root, "", 0, result);
            return result;
        }

        private void CollectFields(MessageDescriptor descriptor, string prefix, int depth, List<StarCitizenFieldDefinition> result)
        {
            if (depth > MaxDepth) return;

            foreach (var field in descriptor.Fields.InDeclarationOrder())
            {
                if (field.IsMap) continue;
                if (field.FieldType == FieldType.Group || field.FieldType == FieldType.Bytes) continue;

                var path = prefix + field.Name;

                if (field.IsRepeated)
                {
                    result.Add(new StarCitizenFieldDefinition { Path = path, DataType = StarCitizenFieldDefinition.TypeCount });
                    // the first entry serves as the template, the index can be edited in the wizard
                    path += "[0]";
                }

                if (field.FieldType == FieldType.Message)
                {
                    if (!field.IsRepeated)
                    {
                        result.Add(new StarCitizenFieldDefinition { Path = path, DataType = StarCitizenFieldDefinition.TypePresence });
                    }
                    CollectFields(field.MessageType, path + ".", depth + 1, result);
                    continue;
                }

                result.Add(new StarCitizenFieldDefinition
                {
                    Path = path,
                    DataType = DataTypeOf(field),
                    Description = field.FieldType == FieldType.Enum ? DescribeEnum(field.EnumType) : ""
                });
            }
        }

        private static string DataTypeOf(FieldDescriptor field)
        {
            switch (field.FieldType)
            {
                case FieldType.String:
                    return StarCitizenFieldDefinition.TypeString;
                case FieldType.Bool:
                    return StarCitizenFieldDefinition.TypeBool;
                case FieldType.Enum:
                    return StarCitizenFieldDefinition.TypeEnum;
                default:
                    return StarCitizenFieldDefinition.TypeNumber;
            }
        }

        /// <summary>
        /// "0 = UNSPECIFIED, 1 = RETRACTED, ..." - the prefix all names of the enum share is left out.
        /// </summary>
        private static string DescribeEnum(EnumDescriptor enumType)
        {
            var values = enumType.Values;
            var prefix = CommonPrefix(values.Select(v => v.Name).ToList());

            return string.Join(", ", values.Select(v =>
                v.Number.ToString(CultureInfo.InvariantCulture) + " = " + v.Name.Substring(prefix.Length)));
        }

        private static string CommonPrefix(IList<string> names)
        {
            if (names.Count < 2) return "";

            var prefix = names[0];
            foreach (var name in names)
            {
                while (!name.StartsWith(prefix, StringComparison.Ordinal))
                {
                    prefix = prefix.Substring(0, prefix.Length - 1);
                }
            }

            // only cut at a word boundary, so "STATE_OFF" and "STATE_ON" keep "OFF" and "ON"
            var boundary = prefix.LastIndexOf('_');
            return boundary < 0 ? "" : prefix.Substring(0, boundary + 1);
        }

        private CompiledPath Compile(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return Invalid;
            return compiledPaths.GetOrAdd(path.Trim(), Parse);
        }

        private CompiledPath Parse(string path)
        {
            var segments = path.Split('.');
            var steps = new List<Step>();
            var descriptor = root;

            for (var i = 0; i < segments.Length; i++)
            {
                // the previous segment was a plain value, nothing can follow it
                if (descriptor == null) return Invalid;

                if (!TryParseSegment(segments[i], out var name, out var index)) return Invalid;

                var field = descriptor.FindFieldByName(name);
                if (field == null || field.IsMap) return Invalid;
                if (field.FieldType == FieldType.Group || field.FieldType == FieldType.Bytes) return Invalid;
                if (index.HasValue && !field.IsRepeated) return Invalid;

                // a repeated field without index reads its count, so it has to be the last segment
                var isLast = i == segments.Length - 1;
                if (field.IsRepeated && !index.HasValue && !isLast) return Invalid;

                steps.Add(new Step { Field = field, Index = index });
                descriptor = field.FieldType == FieldType.Message ? field.MessageType : null;
            }

            var last = steps[steps.Count - 1];
            var readsCount = last.Field.IsRepeated && !last.Index.HasValue;

            return new CompiledPath
            {
                Steps = steps.ToArray(),
                IsString = last.Field.FieldType == FieldType.String && !readsCount
            };
        }

        /// <summary>
        /// Splits "faces[1]" into the name "faces" and the index 1. A segment without brackets has no index.
        /// </summary>
        private static bool TryParseSegment(string segment, out string name, out int? index)
        {
            name = segment.Trim();
            index = null;

            if (name.Length == 0) return false;

            var open = name.IndexOf('[');
            if (open < 0) return name.IndexOf(']') < 0;
            if (open == 0 || !name.EndsWith("]", StringComparison.Ordinal)) return false;

            var number = name.Substring(open + 1, name.Length - open - 2);
            if (!int.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed)) return false;

            index = parsed;
            name = name.Substring(0, open);
            return true;
        }

        private static object DefaultValue(CompiledPath compiledPath)
        {
            if (compiledPath.IsString) return "";
            return 0d;
        }

        private static object ConvertValue(object value, FieldDescriptor field)
        {
            switch (field.FieldType)
            {
                case FieldType.Message:
                    // a path that ends at a message reads whether the game sends it
                    return value != null ? 1d : 0d;

                case FieldType.String:
                    return value as string ?? "";

                case FieldType.Bool:
                    return (value is bool flag && flag) ? 1d : 0d;

                case FieldType.Enum:
                    return value != null ? (double)Convert.ToInt32(value, CultureInfo.InvariantCulture) : 0d;

                default:
                    return value != null ? Convert.ToDouble(value, CultureInfo.InvariantCulture) : 0d;
            }
        }
    }
}
