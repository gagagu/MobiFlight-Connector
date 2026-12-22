using Microsoft.VisualStudio.TestTools.UnitTesting;
using MobiFlight.Base;
using MobiFlight.Execution;
using MobiFlight.FSUIPC;
using MobiFlight.InputConfig;
using MobiFlight.ProSim;
using MobiFlight.SimConnectMSFS;
using MobiFlight.StarCitizen;
using MobiFlight.xplane;
using Moq;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace MobiFlight.Tests.StarCitizen
{
    [TestClass]
    public class StarCitizenExecutionTests
    {
        private const string FieldPath = "vehicle.state.flight.state.gear";

        private Mock<StarCitizenCacheInterface> mockStarCitizenCache;
        private ConfigItemExecutor executor;

        [TestInitialize]
        public void Setup()
        {
            mockStarCitizenCache = new Mock<StarCitizenCacheInterface>();

            executor = new ConfigItemExecutor(
                new List<IConfigItem>(),
#if ARCAZE
                new Mock<ArcazeCache>().Object,
#endif
                new Mock<FSUIPCCacheInterface>().Object,
                new Mock<SimConnectCacheInterface>().Object,
                new Mock<XplaneCacheInterface>().Object,
                new Mock<MobiFlightCacheInterface>().Object,
                new Mock<ProSimCacheInterface>().Object,
                new Mock<JoystickManager>().Object,
                new Mock<MidiBoardManager>().Object,
                new Mock<InputActionExecutionCache>().Object,
                new OutputConfigItem(),
                mockStarCitizenCache.Object
            );
        }

        private static OutputConfigItem CreateConfig()
        {
            return new OutputConfigItem
            {
                Active = true,
                Source = new StarCitizenSource
                {
                    StarCitizenField = new StarCitizenField { Path = FieldPath }
                }
            };
        }

        [TestMethod]
        public void Execute_ShouldUpdateStatus_WhenStarCitizenNotConnected()
        {
            // Arrange
            var cfg = CreateConfig();
            var updatedValues = new ConcurrentDictionary<string, IConfigItem>();
            mockStarCitizenCache.Setup(c => c.IsConnected()).Returns(false);
            mockStarCitizenCache.Setup(c => c.ReadField(It.IsAny<string>())).Returns(0d);

            // Act
            executor.Execute(cfg, updatedValues);

            // Assert
            Assert.AreEqual("STARCITIZEN_NOT_AVAILABLE", cfg.Status[ConfigItemStatusType.Source]);

            // Arrange
            mockStarCitizenCache.Setup(c => c.IsConnected()).Returns(true);

            // Act
            executor.Execute(cfg, updatedValues);

            // Assert
            Assert.IsEmpty(cfg.Status);
        }

        [TestMethod]
        public void Execute_ShouldReadTheConfiguredField()
        {
            // Arrange
            var cfg = CreateConfig();
            var updatedValues = new ConcurrentDictionary<string, IConfigItem>();
            mockStarCitizenCache.Setup(c => c.IsConnected()).Returns(true);
            mockStarCitizenCache.Setup(c => c.ReadField(FieldPath)).Returns(3d);

            // Act
            executor.Execute(cfg, updatedValues);

            // Assert
            mockStarCitizenCache.Verify(c => c.ReadField(FieldPath), Times.Once);
            Assert.AreEqual("3", cfg.RawValue);
        }

        [TestMethod]
        public void Execute_ShouldReadText()
        {
            // Arrange
            var cfg = CreateConfig();
            var updatedValues = new ConcurrentDictionary<string, IConfigItem>();
            mockStarCitizenCache.Setup(c => c.IsConnected()).Returns(true);
            mockStarCitizenCache.Setup(c => c.ReadField(FieldPath)).Returns("RSI Aurora Mk I MR");

            // Act
            executor.Execute(cfg, updatedValues);

            // Assert
            Assert.AreEqual("RSI Aurora Mk I MR", cfg.RawValue);
        }
    }
}
