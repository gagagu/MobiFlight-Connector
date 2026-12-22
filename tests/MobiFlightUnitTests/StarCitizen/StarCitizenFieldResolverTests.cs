using Microsoft.VisualStudio.TestTools.UnitTesting;
using MobiFlight.StarCitizen;
using Sc.Game.Telemetry.V1;

namespace MobiFlight.Tests.StarCitizen
{
    [TestClass()]
    public class StarCitizenFieldResolverTests
    {
        private StarCitizenFieldResolver resolver;

        [TestInitialize]
        public void Setup()
        {
            resolver = new StarCitizenFieldResolver(TelemetryStreamResponse.Descriptor);
        }

        private static TelemetryStreamResponse CreateFrame()
        {
            return new TelemetryStreamResponse
            {
                Header = new FrameHeader { Sequence = 42 },
                Vehicle = new VehicleFrame
                {
                    State = new VehicleState
                    {
                        Name = "RSI Aurora Mk I MR",
                        LightsEnabled = true,
                        Health = 0.75f,
                        Flight = new VehicleFlight
                        {
                            State = new VehicleFlightState
                            {
                                IsLanded = false,
                                Gear = VehicleComponentDeploymentState.Deployed
                            },
                            Instruments = new VehicleFlightInstruments { Speed = 123.5f }
                        },
                        Shields = new VehicleShields { Level = 0.5f, Faces = { 1f, 0.25f } }
                    }
                },
                Weapons = new WeaponsFrame
                {
                    PresetIndex = 2,
                    Weapons =
                    {
                        new WeaponState { Name = "Badger", ReadyToFire = true },
                        new WeaponState { Name = "Panther" }
                    }
                },
                Actor = new ActorFrame
                {
                    State = new ActorState { UecBalance = 1234567890123L, PlayerName = "Alex" }
                }
            };
        }

        [TestMethod()]
        public void Read_ValuesOfEveryKind()
        {
            var frame = CreateFrame();

            Assert.AreEqual(123.5d, resolver.Read(frame, "vehicle.state.flight.instruments.speed"));
            Assert.AreEqual(1d, resolver.Read(frame, "vehicle.state.lights_enabled"));
            Assert.AreEqual(0d, resolver.Read(frame, "vehicle.state.flight.state.is_landed"));
            Assert.AreEqual(3d, resolver.Read(frame, "vehicle.state.flight.state.gear"));
            Assert.AreEqual("RSI Aurora Mk I MR", resolver.Read(frame, "vehicle.state.name"));
            Assert.AreEqual(42d, resolver.Read(frame, "header.sequence"));
            Assert.AreEqual(1234567890123d, resolver.Read(frame, "actor.state.uec_balance"));
            Assert.AreEqual(2d, resolver.Read(frame, "weapons.preset_index"));
            Assert.AreEqual(0.75d, resolver.Read(frame, "  vehicle.state.health "), "Whitespace around a path is ignored");
        }

        [TestMethod()]
        public void Read_RepeatedFields()
        {
            var frame = CreateFrame();

            Assert.AreEqual(1d, resolver.Read(frame, "vehicle.state.shields.faces[0]"));
            Assert.AreEqual(0.25d, resolver.Read(frame, "vehicle.state.shields.faces[1]"));
            Assert.AreEqual(0d, resolver.Read(frame, "vehicle.state.shields.faces[3]"), "An index beyond the list reads 0");
            Assert.AreEqual(2d, resolver.Read(frame, "vehicle.state.shields.faces"), "Without index the count is read");

            Assert.AreEqual(1d, resolver.Read(frame, "weapons.weapons[0].ready_to_fire"));
            Assert.AreEqual("Panther", resolver.Read(frame, "weapons.weapons[1].name"));
            Assert.AreEqual("", resolver.Read(frame, "weapons.weapons[5].name"));
            Assert.AreEqual(2d, resolver.Read(frame, "weapons.weapons"));
            Assert.AreEqual(1d, resolver.Read(frame, "weapons.weapons[1]"));
            Assert.AreEqual(0d, resolver.Read(frame, "weapons.weapons[2]"));
        }

        [TestMethod()]
        public void Read_PartsTheGameDoesNotSend()
        {
            var frame = CreateFrame();
            Assert.AreEqual(1d, resolver.Read(frame, "vehicle"));

            // on foot the game sends no vehicle part
            frame.Vehicle = null;

            Assert.AreEqual(0d, resolver.Read(frame, "vehicle"));
            Assert.AreEqual(0d, resolver.Read(frame, "vehicle.state.flight.instruments.speed"));
            Assert.AreEqual("", resolver.Read(frame, "vehicle.state.name"));
            Assert.AreEqual(0d, resolver.Read(frame, "vehicle.state.shields.faces"));
        }

        [TestMethod()]
        public void Read_WithoutFrame()
        {
            Assert.AreEqual(0d, resolver.Read(null, "vehicle.state.health"));
            Assert.AreEqual("", resolver.Read(null, "vehicle.state.name"));
        }

        [TestMethod()]
        [DataRow(null)]
        [DataRow("")]
        [DataRow("  ")]
        [DataRow("nope")]
        [DataRow("vehicle.nope")]
        [DataRow("vehicle.state.name.more")]
        [DataRow("vehicle[0]")]
        [DataRow("vehicle.state.shields.faces[x]")]
        [DataRow("vehicle.state.shields.faces[-1]")]
        [DataRow("vehicle.state.shields.faces[1")]
        [DataRow("vehicle.state.shields.faces]")]
        [DataRow("weapons.weapons.name")]
        [DataRow("vehicle..state")]
        [DataRow(".vehicle")]
        [DataRow("vehicle.")]
        [DataRow("[0]")]
        public void Read_InvalidPath_ReturnsNull(string path)
        {
            Assert.IsFalse(resolver.IsValidPath(path));
            Assert.IsNull(resolver.Read(CreateFrame(), path));
        }

        [TestMethod()]
        public void ListFields_DescribesTheSchema()
        {
            var fields = resolver.ListFields();
            var byPath = fields.ToDictionary(f => f.Path);

            Assert.AreEqual(fields.Count, byPath.Count, "Every path is listed once");

            Assert.AreEqual(StarCitizenFieldDefinition.TypeNumber, byPath["vehicle.state.flight.instruments.speed"].DataType);
            Assert.AreEqual(StarCitizenFieldDefinition.TypeBool, byPath["vehicle.state.lights_enabled"].DataType);
            Assert.AreEqual(StarCitizenFieldDefinition.TypeString, byPath["vehicle.state.name"].DataType);
            Assert.AreEqual(StarCitizenFieldDefinition.TypePresence, byPath["vehicle"].DataType);
            Assert.AreEqual(StarCitizenFieldDefinition.TypeCount, byPath["vehicle.state.shields.faces"].DataType);
            Assert.AreEqual(StarCitizenFieldDefinition.TypeNumber, byPath["vehicle.state.shields.faces[0]"].DataType);
            Assert.AreEqual(StarCitizenFieldDefinition.TypeBool, byPath["weapons.weapons[0].ready_to_fire"].DataType);

            var gear = byPath["vehicle.state.flight.state.gear"];
            Assert.AreEqual(StarCitizenFieldDefinition.TypeEnum, gear.DataType);
            Assert.AreEqual("0 = UNSPECIFIED, 1 = RETRACTED, 2 = DEPLOYING, 3 = DEPLOYED, 4 = RETRACTING", gear.Description);
        }

        [TestMethod()]
        public void ListFields_EveryPathCanBeRead()
        {
            var frame = CreateFrame();

            foreach (var field in resolver.ListFields())
            {
                Assert.IsTrue(resolver.IsValidPath(field.Path), field.Path);

                var value = resolver.Read(frame, field.Path);
                if (field.DataType == StarCitizenFieldDefinition.TypeString)
                {
                    Assert.IsInstanceOfType(value, typeof(string), field.Path);
                }
                else
                {
                    Assert.IsInstanceOfType(value, typeof(double), field.Path);
                }
            }
        }
    }
}
