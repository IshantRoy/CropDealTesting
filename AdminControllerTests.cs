using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;
using CropDealAPI.Controllers;
using CropDealAPI.Services;
using CropDealAPI.DTOs;

namespace CropDealAPI.Tests
{
    public class AdminControllerTests
    {
        private readonly Mock<IAdminService> _mockAdminService;
        private readonly AdminController _controller;

        public AdminControllerTests()
        {
            _mockAdminService = new Mock<IAdminService>();
            _controller = new AdminController(_mockAdminService.Object);
            
            // Setup fake admin user context
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, "1"),
                new Claim(ClaimTypes.Role, "Admin")
            };
            var identity = new ClaimsIdentity(claims, "TestAuthType");
            var claimsPrincipal = new ClaimsPrincipal(identity);
            
            _controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = claimsPrincipal }
            };
        }

        #region User Management Tests

        [Fact]
        public async Task GetAllUsers_ValidPagination_ReturnsOkWithUsers()
        {
            // Arrange
            var users = new List<AdminUserDTO>
            {
                new AdminUserDTO { Id = 1, Name = "John Doe", Email = "john@test.com", Role = "Farmer", IsActive = true, CreatedAt = DateTime.Now },
                new AdminUserDTO { Id = 2, Name = "Jane Smith", Email = "jane@test.com", Role = "Dealer", IsActive = true, CreatedAt = DateTime.Now }
            };

            _mockAdminService.Setup(service => service.GetAllUsersAsync(1, 10))
                            .ReturnsAsync(users);

            // Act
            var result = await _controller.GetAllUsers();

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            Assert.NotNull(okResult.Value);
            
            // Verify the response contains data, page, and pageSize
            var responseType = okResult.Value.GetType();
            var dataProperty = responseType.GetProperty("data");
            var usersReturned = dataProperty?.GetValue(okResult.Value) as IEnumerable<AdminUserDTO>;
            
            Assert.NotNull(usersReturned);
            Assert.Equal(2, usersReturned.Count());
        }

        [Fact]
        public async Task GetUserById_ExistingUser_ReturnsOkWithUser()
        {
            // Arrange
            var user = new AdminUserDTO { Id = 1, Name = "John Doe", Email = "john@test.com", Role = "Farmer", IsActive = true, CreatedAt = DateTime.Now };
            
            _mockAdminService.Setup(service => service.GetUserByIdAsync(1))
                            .ReturnsAsync(user);

            // Act
            var result = await _controller.GetUserById(1);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            var returnedUser = Assert.IsType<AdminUserDTO>(okResult.Value);
            Assert.Equal("John Doe", returnedUser.Name);
        }

        [Fact]
        public async Task GetUserById_NonExistingUser_ReturnsNotFound()
        {
            // Arrange
            _mockAdminService.Setup(service => service.GetUserByIdAsync(999))
                            .ReturnsAsync((AdminUserDTO?)null);

            // Act
            var result = await _controller.GetUserById(999);

            // Assert
            var notFoundResult = Assert.IsType<NotFoundObjectResult>(result);
            Assert.NotNull(notFoundResult.Value);
        }

        [Fact]
        public async Task DeactivateUser_ValidUser_ReturnsOkWithMessage()
        {
            // Arrange
            _mockAdminService.Setup(service => service.DeactivateUserAsync(1))
                            .ReturnsAsync("User deactivated successfully.");

            // Act
            var result = await _controller.DeactivateUser(1);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            Assert.NotNull(okResult.Value);
        }

        [Fact]
        public async Task DeactivateUser_InvalidUser_ReturnsBadRequest()
        {
            // Arrange
            _mockAdminService.Setup(service => service.DeactivateUserAsync(999))
                            .ReturnsAsync("Error: User not found.");

            // Act
            var result = await _controller.DeactivateUser(999);

            // Assert
            var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
            Assert.NotNull(badRequestResult.Value);
        }

        [Fact]
        public async Task DeleteUser_ValidUser_ReturnsOkWithMessage()
        {
            // Arrange
            _mockAdminService.Setup(service => service.DeleteUserAsync(1))
                            .ReturnsAsync("User deleted successfully.");

            // Act
            var result = await _controller.DeleteUser(1);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            Assert.NotNull(okResult.Value);
        }

        [Fact]
        public async Task DeleteUser_InvalidUser_ReturnsBadRequest()
        {
            // Arrange
            _mockAdminService.Setup(service => service.DeleteUserAsync(999))
                            .ReturnsAsync("Error: User not found.");

            // Act
            var result = await _controller.DeleteUser(999);

            // Assert
            var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
            Assert.NotNull(badRequestResult.Value);
        }

        [Fact]
        public async Task GetUserStats_ReturnsOkWithStats()
        {
            // Arrange
            var stats = new UserStatsDTO
            {
                TotalUsers = 100,
                ActiveUsers = 95,
                InactiveUsers = 5,
                TotalFarmers = 50,
                TotalDealers = 45,
                TotalAdmins = 5
            };

            _mockAdminService.Setup(service => service.GetUserStatsAsync())
                            .ReturnsAsync(stats);

            // Act
            var result = await _controller.GetUserStats();

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            var returnedStats = Assert.IsType<UserStatsDTO>(okResult.Value);
            Assert.Equal(100, returnedStats.TotalUsers);
            Assert.Equal(50, returnedStats.TotalFarmers);
        }

        #endregion

        #region Order Management Tests

        [Fact]
        public async Task GetAllOrders_ValidPagination_ReturnsOkWithOrders()
        {
            // Arrange
            var orders = new List<AdminOrderDTO>
            {
                new AdminOrderDTO { Id = 1, CropId = 1, DealerId = 1, DealerName = "Dealer One", CropType = "Wheat", FarmerId = 1, FarmerName = "Farmer One", QuantityBought = 50, TotalPrice = 5000, OrderDate = DateTime.Now, Status = "Pending" },
                new AdminOrderDTO { Id = 2, CropId = 2, DealerId = 2, DealerName = "Dealer Two", CropType = "Rice", FarmerId = 2, FarmerName = "Farmer Two", QuantityBought = 100, TotalPrice = 10000, OrderDate = DateTime.Now, Status = "Completed" }
            };

            _mockAdminService.Setup(service => service.GetAllOrdersAsync(1, 10))
                            .ReturnsAsync(orders);

            // Act
            var result = await _controller.GetAllOrders();

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            Assert.NotNull(okResult.Value);
            
            var responseType = okResult.Value.GetType();
            var dataProperty = responseType.GetProperty("data");
            var ordersReturned = dataProperty?.GetValue(okResult.Value) as IEnumerable<AdminOrderDTO>;
            
            Assert.NotNull(ordersReturned);
            Assert.Equal(2, ordersReturned.Count());
        }

        [Fact]
        public async Task GetOrderById_ExistingOrder_ReturnsOkWithOrder()
        {
            // Arrange
            var order = new AdminOrderDTO { Id = 1, CropId = 1, DealerId = 1, DealerName = "Dealer One", CropType = "Wheat", FarmerId = 1, FarmerName = "Farmer One", QuantityBought = 50, TotalPrice = 5000, OrderDate = DateTime.Now, Status = "Pending" };
            
            _mockAdminService.Setup(service => service.GetOrderByIdAsync(1))
                            .ReturnsAsync(order);

            // Act
            var result = await _controller.GetOrderById(1);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            var returnedOrder = Assert.IsType<AdminOrderDTO>(okResult.Value);
            Assert.Equal("Wheat", returnedOrder.CropType);
        }

        [Fact]
        public async Task GetOrderById_NonExistingOrder_ReturnsNotFound()
        {
            // Arrange
            _mockAdminService.Setup(service => service.GetOrderByIdAsync(999))
                            .ReturnsAsync((AdminOrderDTO?)null);

            // Act
            var result = await _controller.GetOrderById(999);

            // Assert
            var notFoundResult = Assert.IsType<NotFoundObjectResult>(result);
            Assert.NotNull(notFoundResult.Value);
        }

        [Fact]
        public async Task UpdateOrderStatus_ValidStatus_ReturnsOkWithMessage()
        {
            // Arrange
            var statusUpdate = new OrderStatusUpdateDTO { Status = "Completed" };
            _mockAdminService.Setup(service => service.UpdateOrderStatusAsync(1, "Completed"))
                            .ReturnsAsync("Order status updated successfully.");

            // Act
            var result = await _controller.UpdateOrderStatus(1, statusUpdate);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            Assert.NotNull(okResult.Value);
        }

        [Fact]
        public async Task UpdateOrderStatus_EmptyStatus_ReturnsBadRequest()
        {
            // Arrange
            var statusUpdate = new OrderStatusUpdateDTO { Status = "" };

            // Act
            var result = await _controller.UpdateOrderStatus(1, statusUpdate);

            // Assert
            var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
            Assert.NotNull(badRequestResult.Value);
        }

        [Fact]
        public async Task UpdateOrderStatus_InvalidOrder_ReturnsBadRequest()
        {
            // Arrange
            var statusUpdate = new OrderStatusUpdateDTO { Status = "Completed" };
            _mockAdminService.Setup(service => service.UpdateOrderStatusAsync(999, "Completed"))
                            .ReturnsAsync("Error: Order not found.");

            // Act
            var result = await _controller.UpdateOrderStatus(999, statusUpdate);

            // Assert
            var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
            Assert.NotNull(badRequestResult.Value);
        }

        [Fact]
        public async Task GetOrderAnalytics_ReturnsOkWithAnalytics()
        {
            // Arrange
            var analytics = new OrderAnalyticsDTO
            {
                TotalOrders = 100,
                PendingOrders = 20,
                CompletedOrders = 75,
                TotalRevenue = 500000,
                AverageOrderValue = 5000,
                TotalQuantitySold = 10000,
                LastOrderDate = DateTime.Now
            };

            _mockAdminService.Setup(service => service.GetOrderAnalyticsAsync())
                            .ReturnsAsync(analytics);

            // Act
            var result = await _controller.GetOrderAnalytics();

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            var returnedAnalytics = Assert.IsType<OrderAnalyticsDTO>(okResult.Value);
            Assert.Equal(100, returnedAnalytics.TotalOrders);
            Assert.Equal(500000, returnedAnalytics.TotalRevenue);
        }

        #endregion

        #region Crop Management Tests

        [Fact]
        public async Task GetAllCrops_ValidPagination_ReturnsOkWithCrops()
        {
            // Arrange
            var crops = new List<AdminCropDTO>
            {
                new AdminCropDTO { Id = 1, FarmerId = 1, FarmerName = "Farmer One", CropType = "Wheat", QuantityAvailable = 100, Location = "Punjab", PricePerKg = 25, Status = "Available", CreatedAt = DateTime.Now },
                new AdminCropDTO { Id = 2, FarmerId = 2, FarmerName = "Farmer Two", CropType = "Rice", QuantityAvailable = 200, Location = "Haryana", PricePerKg = 30, Status = "Available", CreatedAt = DateTime.Now }
            };

            _mockAdminService.Setup(service => service.GetAllCropsAsync(1, 10))
                            .ReturnsAsync(crops);

            // Act
            var result = await _controller.GetAllCrops();

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            Assert.NotNull(okResult.Value);
            
            var responseType = okResult.Value.GetType();
            var dataProperty = responseType.GetProperty("data");
            var cropsReturned = dataProperty?.GetValue(okResult.Value) as IEnumerable<AdminCropDTO>;
            
            Assert.NotNull(cropsReturned);
            Assert.Equal(2, cropsReturned.Count());
        }

        [Fact]
        public async Task GetCropById_ExistingCrop_ReturnsOkWithCrop()
        {
            // Arrange
            var crop = new AdminCropDTO { Id = 1, FarmerId = 1, FarmerName = "Farmer One", CropType = "Wheat", QuantityAvailable = 100, Location = "Punjab", PricePerKg = 25, Status = "Available", CreatedAt = DateTime.Now };
            
            _mockAdminService.Setup(service => service.GetCropByIdAsync(1))
                            .ReturnsAsync(crop);

            // Act
            var result = await _controller.GetCropById(1);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            var returnedCrop = Assert.IsType<AdminCropDTO>(okResult.Value);
            Assert.Equal("Wheat", returnedCrop.CropType);
        }

        [Fact]
        public async Task GetCropById_NonExistingCrop_ReturnsNotFound()
        {
            // Arrange
            _mockAdminService.Setup(service => service.GetCropByIdAsync(999))
                            .ReturnsAsync((AdminCropDTO?)null);

            // Act
            var result = await _controller.GetCropById(999);

            // Assert
            var notFoundResult = Assert.IsType<NotFoundObjectResult>(result);
            Assert.NotNull(notFoundResult.Value);
        }

        [Fact]
        public async Task UpdateCropStatus_ValidStatus_ReturnsOkWithMessage()
        {
            // Arrange
            var statusUpdate = new AdminCropStatusUpdateDTO { Status = "Sold Out" };
            _mockAdminService.Setup(service => service.UpdateCropStatusAsync(1, "Sold Out"))
                            .ReturnsAsync("Crop status updated successfully.");

            // Act
            var result = await _controller.UpdateCropStatus(1, statusUpdate);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            Assert.NotNull(okResult.Value);
        }

        [Fact]
        public async Task UpdateCropStatus_EmptyStatus_ReturnsBadRequest()
        {
            // Arrange
            var statusUpdate = new AdminCropStatusUpdateDTO { Status = "" };

            // Act
            var result = await _controller.UpdateCropStatus(1, statusUpdate);

            // Assert
            var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
            Assert.NotNull(badRequestResult.Value);
        }

        [Fact]
        public async Task UpdateCropStatus_InvalidCrop_ReturnsBadRequest()
        {
            // Arrange
            var statusUpdate = new AdminCropStatusUpdateDTO { Status = "Suspended" };
            _mockAdminService.Setup(service => service.UpdateCropStatusAsync(999, "Suspended"))
                            .ReturnsAsync("Error: Crop not found.");

            // Act
            var result = await _controller.UpdateCropStatus(999, statusUpdate);

            // Assert
            var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
            Assert.NotNull(badRequestResult.Value);
        }

        [Fact]
        public async Task DeleteCrop_ValidCrop_ReturnsOkWithMessage()
        {
            // Arrange
            _mockAdminService.Setup(service => service.DeleteCropAsync(1))
                            .ReturnsAsync("Crop deleted successfully.");

            // Act
            var result = await _controller.DeleteCrop(1);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            Assert.NotNull(okResult.Value);
        }

        [Fact]
        public async Task DeleteCrop_InvalidCrop_ReturnsBadRequest()
        {
            // Arrange
            _mockAdminService.Setup(service => service.DeleteCropAsync(999))
                            .ReturnsAsync("Error: Crop not found.");

            // Act
            var result = await _controller.DeleteCrop(999);

            // Assert
            var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
            Assert.NotNull(badRequestResult.Value);
        }

        #endregion

        #region Dashboard Analytics Tests

        [Fact]
        public async Task GetDashboardStats_ReturnsOkWithStats()
        {
            // Arrange
            var stats = new DashboardStatsDTO
            {
                TotalUsers = 100,
                ActiveUsers = 95,
                TotalFarmers = 50,
                TotalDealers = 45,
                TotalAdmins = 5,
                TotalCrops = 200,
                AvailableCrops = 150,
                SoldOutCrops = 50,
                TotalOrders = 500,
                PendingOrders = 50,
                CompletedOrders = 440,
                TotalRevenue = 2500000,
                AverageOrderValue = 5000,
                TotalSubscriptions = 75
            };

            _mockAdminService.Setup(service => service.GetDashboardStatsAsync())
                            .ReturnsAsync(stats);

            // Act
            var result = await _controller.GetDashboardStats();

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            var returnedStats = Assert.IsType<DashboardStatsDTO>(okResult.Value);
            Assert.Equal(100, returnedStats.TotalUsers);
            Assert.Equal(500, returnedStats.TotalOrders);
            Assert.Equal(2500000, returnedStats.TotalRevenue);
        }

        #endregion
    }
}