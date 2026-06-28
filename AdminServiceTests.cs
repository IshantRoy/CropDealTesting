using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;
using CropDealAPI.Data;
using CropDealAPI.Services;
using CropDealAPI.Models;
using CropDealAPI.DTOs;

namespace CropDealAPI.Tests
{
    public class AdminServiceTests : IDisposable
    {
        private readonly ApplicationDbContext _context;
        private readonly AdminService _adminService;

        public AdminServiceTests()
        {
            // Setup in-memory database for testing
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            _context = new ApplicationDbContext(options);
            _adminService = new AdminService(_context);

            // Seed test data
            SeedTestData();
        }

        private void SeedTestData()
        {
            var users = new List<User>
            {
                new User { Id = 1, Name = "John Farmer", Email = "john@test.com", Role = "Farmer", IsActive = true },
                new User { Id = 2, Name = "Jane Dealer", Email = "jane@test.com", Role = "Dealer", IsActive = true },
                new User { Id = 3, Name = "Bob Admin", Email = "bob@test.com", Role = "Admin", IsActive = true },
                new User { Id = 4, Name = "Alice Farmer", Email = "alice@test.com", Role = "Farmer", IsActive = false }
            };

            var crops = new List<CropDealAPI.Models.Crop>
            {
                new CropDealAPI.Models.Crop { Id = 1, FarmerId = 1, CropType = "Wheat", QuantityAvailable = 100, Location = "Punjab", PricePerKg = 25, Status = "Available" },
                new CropDealAPI.Models.Crop { Id = 2, FarmerId = 1, CropType = "Rice", QuantityAvailable = 200, Location = "Haryana", PricePerKg = 30, Status = "Available" },
                new CropDealAPI.Models.Crop { Id = 3, FarmerId = 4, CropType = "Corn", QuantityAvailable = 0, Location = "Maharashtra", PricePerKg = 20, Status = "Sold Out" }
            };

            var orders = new List<Order>
            {
                new Order { Id = 1, CropId = 1, DealerId = 2, Dealer = users[1], Crop = crops[0], QuantityBought = 50, TotalPrice = 5000, OrderDate = DateTime.Now, Status = "Completed" },
                new Order { Id = 2, CropId = 2, DealerId = 2, Dealer = users[1], Crop = crops[1], QuantityBought = 100, TotalPrice = 10000, OrderDate = DateTime.Now, Status = "Pending" },
                new Order { Id = 3, CropId = 1, DealerId = 2, Dealer = users[1], Crop = crops[0], QuantityBought = 30, TotalPrice = 3000, OrderDate = DateTime.Now.AddDays(-1), Status = "Completed" }
            };

            var subscriptions = new List<Subscription>
            {
                new Subscription { Id = 1, DealerId = 2, CropType = "Wheat" },
                new Subscription { Id = 2, DealerId = 2, CropType = "Rice" }
            };

            _context.Users.AddRange(users);
            _context.Crops.AddRange(crops);
            _context.Orders.AddRange(orders);
            _context.Subscriptions.AddRange(subscriptions);
            _context.SaveChanges();
        }

        public void Dispose()
        {
            _context.Database.EnsureDeleted();
            _context.Dispose();
        }

        #region User Management Tests

        [Fact]
        public async Task GetAllUsersAsync_ReturnsUsersWithPagination()
        {
            // Act
            var result = await _adminService.GetAllUsersAsync(1, 10);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(4, result.Count());
        }

        [Fact]
        public async Task GetAllUsersAsync_WithPagination_ReturnsCorrectPage()
        {
            // Act
            var result = await _adminService.GetAllUsersAsync(1, 2);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(2, result.Count());
        }

        [Fact]
        public async Task GetUserByIdAsync_ExistingUser_ReturnsUser()
        {
            // Act
            var result = await _adminService.GetUserByIdAsync(1);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("John Farmer", result.Name);
            Assert.Equal("Farmer", result.Role);
            Assert.True(result.IsActive);
        }

        [Fact]
        public async Task GetUserByIdAsync_NonExistingUser_ReturnsNull()
        {
            // Act
            var result = await _adminService.GetUserByIdAsync(999);

            // Assert
            Assert.Null(result);
        }

        [Fact]
        public async Task DeactivateUserAsync_ValidUser_DeactivatesSuccessfully()
        {
            // Act
            var result = await _adminService.DeactivateUserAsync(1);

            // Assert
            Assert.Contains("deactivated successfully", result);
            
            var user = await _context.Users.FindAsync(1);
            Assert.False(user!.IsActive);
        }

        [Fact]
        public async Task DeactivateUserAsync_AdminUser_ReturnsError()
        {
            // Act
            var result = await _adminService.DeactivateUserAsync(3);

            // Assert
            Assert.Contains("Error", result);
            Assert.Contains("Cannot deactivate Admin users", result);
        }

        [Fact]
        public async Task DeactivateUserAsync_NonExistingUser_ReturnsError()
        {
            // Act
            var result = await _adminService.DeactivateUserAsync(999);

            // Assert
            Assert.Contains("Error", result);
            Assert.Contains("User not found", result);
        }

        [Fact]
        public async Task DeleteUserAsync_ValidUser_DeletesSuccessfully()
        {
            // Act
            var result = await _adminService.DeleteUserAsync(1);

            // Assert
            Assert.Contains("has been removed", result);
            
            var user = await _context.Users.FindAsync(1);
            Assert.False(user!.IsActive); // Soft delete
        }

        [Fact]
        public async Task DeleteUserAsync_AdminUser_ReturnsError()
        {
            // Act
            var result = await _adminService.DeleteUserAsync(3);

            // Assert
            Assert.Contains("Error", result);
            Assert.Contains("Cannot delete Admin users", result);
        }

        [Fact]
        public async Task DeleteUserAsync_NonExistingUser_ReturnsError()
        {
            // Act
            var result = await _adminService.DeleteUserAsync(999);

            // Assert
            Assert.Contains("Error", result);
            Assert.Contains("User not found", result);
        }

        [Fact]
        public async Task GetUserStatsAsync_ReturnsCorrectStatistics()
        {
            // Act
            var result = await _adminService.GetUserStatsAsync();

            // Assert
            Assert.NotNull(result);
            Assert.Equal(4, result.TotalUsers);
            Assert.Equal(3, result.ActiveUsers);
            Assert.Equal(1, result.InactiveUsers);
            Assert.Equal(2, result.TotalFarmers);
            Assert.Equal(1, result.TotalDealers);
            Assert.Equal(1, result.TotalAdmins);
        }

        #endregion

        #region Order Management Tests

        [Fact]
        public async Task GetAllOrdersAsync_ReturnsOrdersWithPagination()
        {
            // Act
            var result = await _adminService.GetAllOrdersAsync(1, 10);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(3, result.Count());
        }

        [Fact]
        public async Task GetAllOrdersAsync_WithPagination_ReturnsCorrectPage()
        {
            // Act
            var result = await _adminService.GetAllOrdersAsync(1, 2);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(2, result.Count());
        }

        [Fact]
        public async Task GetOrderByIdAsync_ExistingOrder_ReturnsOrder()
        {
            // Act
            var result = await _adminService.GetOrderByIdAsync(1);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("Wheat", result.CropType);
            Assert.Equal("John Farmer", result.FarmerName);
            Assert.Equal("Jane Dealer", result.DealerName);
            Assert.Equal(50, result.QuantityBought);
            Assert.Equal(5000, result.TotalPrice);
        }

        [Fact]
        public async Task GetOrderByIdAsync_NonExistingOrder_ReturnsNull()
        {
            // Act
            var result = await _adminService.GetOrderByIdAsync(999);

            // Assert
            Assert.Null(result);
        }

        [Fact]
        public async Task UpdateOrderStatusAsync_ValidStatus_UpdatesSuccessfully()
        {
            // Act
            var result = await _adminService.UpdateOrderStatusAsync(2, "Completed");

            // Assert
            Assert.Contains("status updated", result);
            
            var order = await _context.Orders.FindAsync(2);
            Assert.Equal("Completed", order!.Status);
        }

        [Fact]
        public async Task UpdateOrderStatusAsync_InvalidStatus_ReturnsError()
        {
            // Act
            var result = await _adminService.UpdateOrderStatusAsync(1, "InvalidStatus");

            // Assert
            Assert.Contains("Error", result);
            Assert.Contains("Invalid status", result);
        }

        [Fact]
        public async Task UpdateOrderStatusAsync_NonExistingOrder_ReturnsError()
        {
            // Act
            var result = await _adminService.UpdateOrderStatusAsync(999, "Completed");

            // Assert
            Assert.Contains("Error", result);
            Assert.Contains("Order not found", result);
        }

        [Fact]
        public async Task GetOrderAnalyticsAsync_ReturnsCorrectAnalytics()
        {
            // Act
            var result = await _adminService.GetOrderAnalyticsAsync();

            // Assert
            Assert.NotNull(result);
            Assert.Equal(3, result.TotalOrders);
            Assert.Equal(1, result.PendingOrders);
            Assert.Equal(2, result.CompletedOrders);
            Assert.Equal(18000, result.TotalRevenue);
            Assert.Equal(180, result.TotalQuantitySold);
            Assert.NotNull(result.LastOrderDate);
        }

        #endregion

        #region Crop Management Tests

        [Fact]
        public async Task GetAllCropsAsync_ReturnsCropsWithPagination()
        {
            // Act
            var result = await _adminService.GetAllCropsAsync(1, 10);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(3, result.Count());
        }

        [Fact]
        public async Task GetAllCropsAsync_WithPagination_ReturnsCorrectPage()
        {
            // Act
            var result = await _adminService.GetAllCropsAsync(1, 2);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(2, result.Count());
        }

        [Fact]
        public async Task GetCropByIdAsync_ExistingCrop_ReturnsCrop()
        {
            // Act
            var result = await _adminService.GetCropByIdAsync(1);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("Wheat", result.CropType);
            Assert.Equal("John Farmer", result.FarmerName);
            Assert.Equal(100, result.QuantityAvailable);
            Assert.Equal("Available", result.Status);
        }

        [Fact]
        public async Task GetCropByIdAsync_NonExistingCrop_ReturnsNull()
        {
            // Act
            var result = await _adminService.GetCropByIdAsync(999);

            // Assert
            Assert.Null(result);
        }

        [Fact]
        public async Task UpdateCropStatusAsync_ValidStatus_UpdatesSuccessfully()
        {
            // Act
            var result = await _adminService.UpdateCropStatusAsync(1, "Sold Out");

            // Assert
            Assert.Contains("status updated", result);
            
            var crop = await _context.Crops.FindAsync(1);
            Assert.Equal("Sold Out", crop!.Status);
        }

        [Fact]
        public async Task UpdateCropStatusAsync_InvalidStatus_ReturnsError()
        {
            // Act
            var result = await _adminService.UpdateCropStatusAsync(1, "InvalidStatus");

            // Assert
            Assert.Contains("Error", result);
            Assert.Contains("Invalid status", result);
        }

        [Fact]
        public async Task UpdateCropStatusAsync_NonExistingCrop_ReturnsError()
        {
            // Act
            var result = await _adminService.UpdateCropStatusAsync(999, "Suspended");

            // Assert
            Assert.Contains("Error", result);
            Assert.Contains("Crop not found", result);
        }

        [Fact]
        public async Task DeleteCropAsync_ValidCrop_DeletesSuccessfully()
        {
            // Arrange
            var initialCount = await _context.Crops.CountAsync();

            // Act
            var result = await _adminService.DeleteCropAsync(3);

            // Assert
            Assert.Contains("has been deleted", result);
            
            var finalCount = await _context.Crops.CountAsync();
            Assert.Equal(initialCount - 1, finalCount);
        }

        [Fact]
        public async Task DeleteCropAsync_NonExistingCrop_ReturnsError()
        {
            // Act
            var result = await _adminService.DeleteCropAsync(999);

            // Assert
            Assert.Contains("Error", result);
            Assert.Contains("Crop not found", result);
        }

        #endregion

        #region Dashboard Analytics Tests

        [Fact]
        public async Task GetDashboardStatsAsync_ReturnsCompleteStatistics()
        {
            // Act
            var result = await _adminService.GetDashboardStatsAsync();

            // Assert
            Assert.NotNull(result);
            
            // User stats
            Assert.Equal(4, result.TotalUsers);
            Assert.Equal(3, result.ActiveUsers);
            Assert.Equal(2, result.TotalFarmers);
            Assert.Equal(1, result.TotalDealers);
            Assert.Equal(1, result.TotalAdmins);
            
            // Crop stats
            Assert.Equal(3, result.TotalCrops);
            Assert.Equal(2, result.AvailableCrops);
            Assert.Equal(1, result.SoldOutCrops);
            
            // Order stats
            Assert.Equal(3, result.TotalOrders);
            Assert.Equal(1, result.PendingOrders);
            Assert.Equal(2, result.CompletedOrders);
            Assert.Equal(18000, result.TotalRevenue);
            
            // Subscription stats
            Assert.Equal(2, result.TotalSubscriptions);
            
            // Top performers
            Assert.NotNull(result.TopFarmers);
            Assert.NotNull(result.TopDealers);
            Assert.NotNull(result.TopCrops);
        }

        [Fact]
        public async Task GetDashboardStatsAsync_ReturnsTopFarmers()
        {
            // Act
            var result = await _adminService.GetDashboardStatsAsync();

            // Assert
            Assert.NotNull(result.TopFarmers);
            Assert.NotEmpty(result.TopFarmers);
            Assert.Equal(1, result.TopFarmers.First().FarmerId);
            Assert.Equal("John Farmer", result.TopFarmers.First().FarmerName);
        }

        [Fact]
        public async Task GetDashboardStatsAsync_ReturnsTopDealers()
        {
            // Act
            var result = await _adminService.GetDashboardStatsAsync();

            // Assert
            Assert.NotNull(result.TopDealers);
            Assert.NotEmpty(result.TopDealers);
            Assert.Equal(2, result.TopDealers.First().DealerId);
            Assert.Equal("Jane Dealer", result.TopDealers.First().DealerName);
        }

        [Fact]
        public async Task GetDashboardStatsAsync_ReturnsTopCrops()
        {
            // Act
            var result = await _adminService.GetDashboardStatsAsync();

            // Assert
            Assert.NotNull(result.TopCrops);
            Assert.NotEmpty(result.TopCrops);
            // Rice (CropId 2) has higher revenue (10000) than Wheat (CropId 1, 8000)
            Assert.Equal(2, result.TopCrops.First().CropId);
            Assert.Equal("Rice", result.TopCrops.First().CropType);
        }

        #endregion
    }
}