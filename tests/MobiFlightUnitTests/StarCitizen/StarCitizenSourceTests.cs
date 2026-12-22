using Microsoft.VisualStudio.TestTools.UnitTesting;
using MobiFlight.Base;
using MobiFlight.StarCitizen;
using Newtonsoft.Json;

namespace MobiFlight.Tests.StarCitizen
{
    [TestClass()]
    public class StarCitizenSourceTests
    {
        private const string FieldPath = "vehicle.state.flight.instruments.speed";

        [TestMethod()]
        public void StarCitizenSourceTest()
        {
            StarCitizenSource source = new StarCitizenSource();
            Assert.IsNotNull(source);
            Assert.AreEqual("STARCITIZEN", source.SourceType);
            Assert.IsNotNull(source.StarCitizenField);
            Assert.AreEqual("", source.StarCitizenField.Path);
        }

        [TestMethod()]
        public void CloneTest()
        {
            StarCitizenSource original = new StarCitizenSource();
            original.StarCitizenField.Path = FieldPath;

            StarCitizenSource clone = (StarCitizenSource)original.Clone();

            Assert.AreNotSame(original, clone, "Cloned object should not be the same reference");
            Assert.AreNotSame(original.StarCitizenField, clone.StarCitizenField, "Cloned field should not be the same reference");
            Assert.AreEqual(FieldPath, clone.StarCitizenField.Path, "Cloned field path should be the same");
        }

        [TestMethod()]
        public void EqualsTest()
        {
            var a = new StarCitizenSource { StarCitizenField = new StarCitizenField { Path = FieldPath } };
            var b = new StarCitizenSource { StarCitizenField = new StarCitizenField { Path = FieldPath } };
            var c = new StarCitizenSource { StarCitizenField = new StarCitizenField { Path = "vehicle.state.health" } };

            Assert.IsTrue(a.Equals(b));
            Assert.IsFalse(a.Equals(c));
            Assert.IsFalse(a.Equals(null));
            Assert.IsFalse(a.Equals(new ProSimSource()));
        }

        [TestMethod()]
        public void JsonSerializationTest()
        {
            var original = new StarCitizenSource { StarCitizenField = new StarCitizenField { Path = FieldPath } };

            string json = JsonConvert.SerializeObject(original);
            var deserialized = JsonConvert.DeserializeObject<StarCitizenSource>(json);

            Assert.AreEqual(original.SourceType, deserialized.SourceType, "SourceType should be preserved through JSON serialization");
            Assert.AreEqual(FieldPath, deserialized.StarCitizenField.Path, "Field path should be preserved through JSON serialization");
        }

        [TestMethod()]
        public void JsonSerializationTest_AsBaseType()
        {
            // The project file stores sources as their base type, the "Type" property selects the class.
            Source original = new StarCitizenSource { StarCitizenField = new StarCitizenField { Path = FieldPath } };

            string json = JsonConvert.SerializeObject(original);
            var deserialized = JsonConvert.DeserializeObject<Source>(json);

            Assert.IsInstanceOfType(deserialized, typeof(StarCitizenSource));
            Assert.AreEqual(FieldPath, (deserialized as StarCitizenSource).StarCitizenField.Path);
        }

        [TestMethod()]
        public void SourceFactoryTest()
        {
            Assert.IsInstanceOfType(SourceFactory.Create("starcitizen"), typeof(StarCitizenSource));
        }
    }
}
