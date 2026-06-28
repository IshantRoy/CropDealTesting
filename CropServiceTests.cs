using Moq;
using Xunit;
using CropDealAPI.Services;
using CropDealAPI.Repositories;
using CropDealAPI.Models;
using CropDealAPI.DTOs;

namespace CropDealAPI.Tests
{
    public class CropServiceTests
    {
        [Fact] //[Test]
        public async Task CreateCropAsync_ValidCrop_SavesCropAndSendsEmails()
        {
            // 1. ARRANGE (Set up the fakes)
            var mockCropRepo = new Mock<ICropRepository>();
            var mockSubRepo = new Mock<ISubscriptionRepository>();
            var mockEmailService = new Mock<IEmailService>();

            var cropDto = new CropCreateDTO { CropType = "Wheat", Location = "Punjab", PricePerKg = 25, QuantityAvailable = 100 };
            int farmerId = 1;

            mockCropRepo.Setup(repo => repo.AddCropAsync(It.IsAny<Crop>()))
                        .ReturnsAsync((Crop c) => c);

            mockSubRepo.Setup(repo => repo.GetSubscribedEmailsAsync("Wheat"))
                       .ReturnsAsync(new List<string> { "dealer1@test.com", "dealer2@test.com" });

            var cropService = new CropService(mockCropRepo.Object, mockSubRepo.Object, mockEmailService.Object);

            // 2. ACT (Run the actual method)
            var result = await cropService.CreateCropAsync(cropDto, farmerId);

            // 3. ASSERT (Did it work?)
            Assert.NotNull(result);
            Assert.Equal("Wheat", result.CropType);
            Assert.Equal(farmerId, result.FarmerId);

            // Verify the email service was called exactly twice
            mockEmailService.Verify(
                email => email.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), 
                Times.Exactly(2)
            );
        }
    }
}