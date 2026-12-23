using System;
using System.Collections.Generic;

namespace MobiFlight.InputConfig
{
    public class RetriggerInputAction : InputAction
    {
        public new const String Label = "MobiFlight - Retrigger switches";
        public const String TYPE = "RetriggerInputAction";
        DateTime lastExecution = DateTime.MinValue;

        /// <summary>
        /// When switches were last retriggered by any instance. Actions that must only follow a
        /// deliberate player input (Star Citizen) stay silent right after a retrigger.
        /// </summary>
        public static DateTime LastExecution { get; private set; } = DateTime.MinValue;

        public override object Clone()
        {
            RetriggerInputAction clone = new RetriggerInputAction();
         
            return clone;
        }

        public override void ReadXml(System.Xml.XmlReader reader)
        {
            // Nothing to do
        }

        public override void WriteXml(System.Xml.XmlWriter writer)
        {
            writer.WriteAttributeString("type", TYPE);
        }

        public override void execute(
            CacheCollection cacheCollection,
            InputEventArgs args,
            List<ConfigRefValue> configRefs)
        {
            // only execute if not happened last 1 seconds
            if (DateTime.Now.Ticks  - lastExecution.Ticks < 50000000) return;
            LastExecution = DateTime.Now;

            foreach (MobiFlightModule module in cacheCollection.moduleCache.GetModules()) 
            {
                module.Retrigger();
            }
            foreach (Joystick joystick in cacheCollection.joystickManager.GetJoysticks())
            {
                joystick.Retrigger();
            }

            lastExecution = DateTime.Now;
            LastExecution = lastExecution;
        }

        public override bool Equals(object obj)
        {
            return obj != null && obj is RetriggerInputAction;
        }
    }
}