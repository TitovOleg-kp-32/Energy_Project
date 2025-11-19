﻿using Energy_Project.Models;
using Energy_Project.Services;
using Energy_Project.Services.Interfaces;
using Moq;
using Xunit;

namespace SmartHomeTests
{
    public class EnergyMonitorServiceTests
    {
        private readonly Mock<IDeviceRepository> _deviceRepo = new();
        private readonly Mock<IEnergyPlanRepository> _planRepo = new();
        private readonly Mock<INotificationService> _notify = new();

        /// <summary>
        /// Перевіряє, що CalculateCurrentUsageKwh правильно рахує споживання для активних пристроїв.
        /// </summary>
        [Fact]
        public void CalculateCurrentUsageKwh_ShouldReturnSumOfActiveDevicesInKwh()
        {
            // Arrange
            var devices = new List<Device>
            {
                new Device { Id = 1, IsOn = true,  PowerUsageWatts = 1000 },
                new Device { Id = 2, IsOn = true,  PowerUsageWatts = 500 },
                new Device { Id = 3, IsOn = false, PowerUsageWatts = 2000 }
            };

            _deviceRepo.Setup(r => r.GetAll()).Returns(devices);

            var service = new EnergyMonitorService(_deviceRepo.Object, _planRepo.Object, _notify.Object);

            // Act
            var usageKwh = service.CalculateCurrentUsageKwh();

            // Assert: (1000 + 500) / 1000 = 1.5 kWh
            Assert.Equal(1.5, usageKwh, 3);
        }

        /// <summary>
        /// Перевіряє, що CalculateCurrentUsageKwh повертає 0, якщо активних пристроїв немає.
        /// </summary>
        [Fact]
        public void CalculateCurrentUsageKwh_NoActiveDevices_ShouldReturnZero()
        {
            // Arrange
            var devices = new List<Device>
            {
                new Device { Id = 1, IsOn = false, PowerUsageWatts = 1000 },
                new Device { Id = 2, IsOn = false, PowerUsageWatts = 500 }
            };

            _deviceRepo.Setup(r => r.GetAll()).Returns(devices);

            var service = new EnergyMonitorService(_deviceRepo.Object, _planRepo.Object, _notify.Object);

            // Act
            var usageKwh = service.CalculateCurrentUsageKwh();

            // Assert
            Assert.Equal(0.0, usageKwh);
        }

        /// <summary>
        /// Параметризований тест для різних наборів пристроїв та очікуваних значень kWh.
        /// </summary>
        [Theory]
        [InlineData(new double[] { 1000, 1000 }, new bool[] { true, true }, 2.0)]
        [InlineData(new double[] { 500, 1500 }, new bool[] { true, false }, 0.5)]
        [InlineData(new double[] { 200, 300 }, new bool[] { false, false }, 0.0)]
        public void CalculateCurrentUsageKwh_WithDifferentDevices_ShouldMatchExpected(
            double[] watts,
            bool[] states,
            double expectedKwh)
        {
            // Arrange
            var devices = new List<Device>();
            for (int i = 0; i < watts.Length; i++)
            {
                devices.Add(new Device
                {
                    Id = i + 1,
                    IsOn = states[i],
                    PowerUsageWatts = watts[i]
                });
            }

            _deviceRepo.Setup(r => r.GetAll()).Returns(devices);

            var service = new EnergyMonitorService(_deviceRepo.Object, _planRepo.Object, _notify.Object);

            // Act
            var usageKwh = service.CalculateCurrentUsageKwh();

            // Assert
            Assert.Equal(expectedKwh, usageKwh, 3);
        }

        /// <summary>
        /// Перевіряє, що при перевищенні ліміту енергії надсилається алерт.
        /// </summary>
        [Fact]
        public void CheckForOverload_UsageExceedsLimit_ShouldSendAlert()
        {
            // Arrange
            var devices = new List<Device>
            {
                new Device { Id = 1, IsOn = true, PowerUsageWatts = 3000 } // 3 kWh
            };
            _deviceRepo.Setup(r => r.GetAll()).Returns(devices);

            var plan = new EnergyPlan { DailyLimitKwh = 1.0 };
            _planRepo.Setup(p => p.GetCurrentPlan()).Returns(plan);

            var service = new EnergyMonitorService(_deviceRepo.Object, _planRepo.Object, _notify.Object);

            // Act
            service.CheckForOverload();

            // Assert
            _notify.Verify(n => n.SendAlert(It.Is<string>(
                msg => msg.Contains("Overload") && msg.Contains("3"))),
                Times.Once);
        }

        /// <summary>
        /// Перевіряє, що при неперевищеному ліміті енергії алерт не надсилається.
        /// </summary>
        [Fact]
        public void CheckForOverload_UsageBelowLimit_ShouldNotSendAlert()
        {
            // Arrange
            var devices = new List<Device>
            {
                new Device { Id = 1, IsOn = true, PowerUsageWatts = 500 } // 0.5 kWh
            };
            _deviceRepo.Setup(r => r.GetAll()).Returns(devices);

            var plan = new EnergyPlan { DailyLimitKwh = 1.0 };
            _planRepo.Setup(p => p.GetCurrentPlan()).Returns(plan);

            var service = new EnergyMonitorService(_deviceRepo.Object, _planRepo.Object, _notify.Object);

            // Act
            service.CheckForOverload();

            // Assert
            _notify.Verify(n => n.SendAlert(It.IsAny<string>()), Times.Never);
        }

        /// <summary>
        /// Перевіряє, що UpdateEnergyLimit оновлює ліміт та викликає оновлення плану в репозиторії.
        /// </summary>
        [Fact]
        public void UpdateEnergyLimit_ShouldUpdatePlanAndCallRepository()
        {
            // Arrange
            var plan = new EnergyPlan { DailyLimitKwh = 2.0 };
            _planRepo.Setup(p => p.GetCurrentPlan()).Returns(plan);

            var service = new EnergyMonitorService(_deviceRepo.Object, _planRepo.Object, _notify.Object);

            // Act
            service.UpdateEnergyLimit(5.0);

            // Assert
            _planRepo.Verify(p => p.UpdatePlan(It.Is<EnergyPlan>(
                pl => pl.DailyLimitKwh == 5.0)), Times.Once);
        }
    }
}
