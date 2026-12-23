using Microsoft.VisualStudio.TestTools.UnitTesting;
using MobiFlight.InputConfig;
using MobiFlight.StarCitizen;
using Moq;
using Newtonsoft.Json;
using System;
using System.IO;
using System.Text;
using System.Xml;

namespace MobiFlight.Tests.StarCitizen
{
    [TestClass()]
    public class StarCitizenInputActionTests
    {
        private Mock<StarCitizenCacheInterface> mockCache;
        private CacheCollection cacheCollection;

        [TestInitialize]
        public void Setup()
        {
            mockCache = new Mock<StarCitizenCacheInterface>();
            mockCache.Setup(c => c.IsConnected()).Returns(true);
            cacheCollection = new CacheCollection { starCitizenCache = mockCache.Object };
        }

        [TestMethod()]
        public void DefaultsTest()
        {
            var action = new StarCitizenInputAction();
            Assert.AreEqual("", action.ActionName);
            Assert.AreEqual(0u, action.HoldMs);
            Assert.AreEqual("StarCitizenInputAction", action.Type);
        }

        [TestMethod()]
        public void CloneTest()
        {
            var original = new StarCitizenInputAction { ActionName = "v_invoke_ping", HoldMs = 1500 };
            var clone = (StarCitizenInputAction)original.Clone();

            Assert.AreNotSame(original, clone);
            Assert.AreEqual(original, clone);
        }

        [TestMethod()]
        public void XmlRoundTripTest()
        {
            var original = new StarCitizenInputAction { ActionName = "v_invoke_ping", HoldMs = 1500 };

            var sb = new StringBuilder();
            using (var writer = XmlWriter.Create(sb, new XmlWriterSettings { OmitXmlDeclaration = true }))
            {
                writer.WriteStartElement("onPress");
                original.WriteXml(writer);
                writer.WriteEndElement();
            }
            Assert.AreEqual("<onPress type=\"StarCitizenInputAction\" actionName=\"v_invoke_ping\" holdMs=\"1500\" />", sb.ToString());

            using (var reader = XmlReader.Create(new StringReader(sb.ToString())))
            {
                reader.MoveToContent();
                var action = InputActionFactory.CreateFromXmlReader(reader);
                Assert.IsInstanceOfType(action, typeof(StarCitizenInputAction));
                Assert.AreEqual(original, action);
            }
        }

        [TestMethod()]
        public void ReadXml_MissingOrInvalidValuesTest()
        {
            using (var reader = XmlReader.Create(new StringReader("<onPress type=\"StarCitizenInputAction\" holdMs=\"abc\" />")))
            {
                reader.MoveToContent();
                var action = new StarCitizenInputAction();
                action.ReadXml(reader);

                Assert.AreEqual("", action.ActionName);
                Assert.AreEqual(0u, action.HoldMs);
            }
        }

        [TestMethod()]
        public void JsonRoundTripTest()
        {
            // The project file stores actions as their base type, the "Type" property selects the class.
            InputAction original = new StarCitizenInputAction { ActionName = "v_deploy_landing_system", HoldMs = 0 };

            var json = JsonConvert.SerializeObject(original);
            var deserialized = JsonConvert.DeserializeObject<InputAction>(json);

            Assert.IsInstanceOfType(deserialized, typeof(StarCitizenInputAction));
            Assert.AreEqual(original, deserialized);
        }

        [TestMethod()]
        public void Execute_TriggersTheAction()
        {
            var action = new StarCitizenInputAction { ActionName = "v_invoke_ping", HoldMs = 1500 };

            action.execute(cacheCollection, new InputEventArgs(), null);

            mockCache.Verify(c => c.TriggerAction("v_invoke_ping", 1500u), Times.Once);
        }

        [TestMethod()]
        public void Execute_DoesNothingWithoutNameOrConnection()
        {
            new StarCitizenInputAction().execute(cacheCollection, new InputEventArgs(), null);

            mockCache.Setup(c => c.IsConnected()).Returns(false);
            new StarCitizenInputAction { ActionName = "v_invoke_ping" }.execute(cacheCollection, new InputEventArgs(), null);

            new StarCitizenInputAction { ActionName = "v_invoke_ping" }.execute(new CacheCollection(), new InputEventArgs(), null);

            mockCache.Verify(c => c.TriggerAction(It.IsAny<string>(), It.IsAny<uint>()), Times.Never);
        }

        [TestMethod()]
        public void Execute_IsSilentRightAfterRetrigger()
        {
            // A retrigger replays every switch position without the player touching anything.
            // The licence of the telemetry service allows only deliberate player input.
            var mockModuleCache = new Mock<MobiFlightCacheInterface>();
            mockModuleCache.Setup(m => m.GetModules()).Returns(new System.Collections.Generic.List<MobiFlightModule>());
            var mockJoystickManager = new Mock<JoystickManager>();
            mockJoystickManager.Setup(j => j.GetJoysticks()).Returns(new System.Collections.Generic.List<Joystick>());
            var retriggerCaches = new CacheCollection
            {
                moduleCache = mockModuleCache.Object,
                joystickManager = mockJoystickManager.Object
            };
            new RetriggerInputAction().execute(retriggerCaches, null, null);

            new StarCitizenInputAction { ActionName = "v_toggle_landing_system" }.execute(cacheCollection, new InputEventArgs(), null);

            mockCache.Verify(c => c.TriggerAction(It.IsAny<string>(), It.IsAny<uint>()), Times.Never);
            Assert.IsTrue(DateTime.Now - RetriggerInputAction.LastExecution < StarCitizenInputAction.RetriggerQuietTime);
        }
    }
}
