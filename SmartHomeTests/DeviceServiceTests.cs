using Energy_Project.Models;
using Energy_Project.Services;
using Energy_Project.Services.Interfaces;
using Moq;
using Xunit;

namespace SmartHomeTests
{
    public class DeviceServiceTests
    {
        private readonly Mock<IDeviceRepository> _deviceRepo = new();

        /// <summary>
        /// Перевіряє, що ToggleDevice вмикає пристрій і повертає true.
        /// </summary>
        [Fact]
        public void ToggleDevice_TurnOn_ShouldSetIsOnTrue_AndReturnTrue()
        {
            // Arrange
            var device = new Device { Id = 1, IsOn = false };
            _deviceRepo.Setup(r => r.GetById(1)).Returns(device);

            var service = new DeviceService(_deviceRepo.Object);

            // Act
            var result = service.ToggleDevice(1, true);

            // Assert
            Assert.True(result);
            Assert.Equal(true, device.IsOn);
            _deviceRepo.Verify(r => r.Update(device), Times.Once);
        }

        /// <summary>
        /// Перевіряє, що ToggleDevice вимикає пристрій і повертає false.
        /// </summary>
        [Fact]
        public void ToggleDevice_TurnOff_ShouldSetIsOnFalse_AndReturnFalse()
        {
            // Arrange
            var device = new Device { Id = 1, IsOn = true };
            _deviceRepo.Setup(r => r.GetById(1)).Returns(device);

            var service = new DeviceService(_deviceRepo.Object);

            // Act
            var result = service.ToggleDevice(1, false);

            // Assert
            Assert.False(result);
            Assert.NotEqual(true, device.IsOn);
            _deviceRepo.Verify(r => r.Update(device), Times.Once);
        }

        /// <summary>
        /// Перевіряє, що ToggleDevice кидає ArgumentException, якщо пристрій не знайдено.
        /// </summary>
        [Fact]
        public void ToggleDevice_DeviceNotFound_ShouldThrowArgumentException()
        {
            // Arrange
            _deviceRepo
                .Setup(r => r.GetById(It.IsAny<int>()))
                .Returns((Device?)null);

            var service = new DeviceService(_deviceRepo.Object);

            // Act & Assert
            Assert.Throws<ArgumentException>(() => service.ToggleDevice(42, true));
            _deviceRepo.Verify(r => r.Update(It.IsAny<Device>()), Times.Never);
        }

        /// <summary>
        /// Перевіряє, що GetActiveDevices повертає лише увімкнені пристрої.
        /// </summary>
        [Fact]
        public void GetActiveDevices_ShouldReturnOnlyDevicesThatAreOn()
        {
            // Arrange
            var devices = new List<Device>
            {
                new Device { Id = 1, IsOn = true },
                new Device { Id = 2, IsOn = false },
                new Device { Id = 3, IsOn = true }
            };

            _deviceRepo.Setup(r => r.GetAll()).Returns(devices);

            var service = new DeviceService(_deviceRepo.Object);

            // Act
            var active = service.GetActiveDevices().ToList();

            // Assert
            Assert.NotEmpty(active);
            Assert.Equal(2, active.Count);
            Assert.DoesNotContain(active, d => d.IsOn == false);
            _deviceRepo.Verify(r => r.GetAll(), Times.Once);
        }

        /// <summary>
        /// Перевіряє, що GetActiveDevices повертає порожню колекцію, якщо всі пристрої вимкнені.
        /// </summary>
        [Fact]
        public void GetActiveDevices_AllOff_ShouldReturnEmptyCollection()
        {
            // Arrange
            var devices = new List<Device>
            {
                new Device { Id = 1, IsOn = false },
                new Device { Id = 2, IsOn = false }
            };

            _deviceRepo.Setup(r => r.GetAll()).Returns(devices);

            var service = new DeviceService(_deviceRepo.Object);

            // Act
            var active = service.GetActiveDevices();

            // Assert
            Assert.NotNull(active);
            Assert.Empty(active);
        }
    }
}
