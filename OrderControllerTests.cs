using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;
using CropDealAPI.Controllers;
using CropDealAPI.Repositories;
using CropDealAPI.Models;
using CropDealAPI.DTOs;

namespace CropDealAPI.Tests
{
    public class OrderControllerTests
    {
        [Fact] //[Test]
        public async Task Checkout_ValidOrder_ReturnsOkWithReceipt()
        {
            
            // 1. ARRANGE
            var mockOrderRepo = new Mock<IOrderRepository>();
            var controller = new OrderController(mockOrderRepo.Object);

            // A. Fake the DTO coming from the frontend
            var requestDto = new OrderCreateDTO { CropId = 1, QuantityBought = 50 };

            // B. Fake the Database returning a completed order
            var completedOrder = new Order { Id = 100, CropId = 1, DealerId = 3, QuantityBought = 50, TotalPrice = 5000 };
            mockOrderRepo.Setup(repo => repo.CreateOrderAsync(It.IsAny<Order>()))
                         .ReturnsAsync(completedOrder);

            // C. THE MAGIC: Fake the JWT Token (Logged-in Dealer with ID = 3)
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, "3"),
                new Claim(ClaimTypes.Role, "Dealer")
            };
            var identity = new ClaimsIdentity(claims, "TestAuthType");
            var claimsPrincipal = new ClaimsPrincipal(identity);

            // Inject the fake user into the Controller's context
            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = claimsPrincipal }
            };


            // ==========================================
            // 2. ACT
            // ==========================================
            var result = await controller.Checkout(requestDto);


            // ==========================================
            // 3. ASSERT
            // ==========================================
            
            // A. Did it return a 200 OK?
            var okResult = Assert.IsType<OkObjectResult>(result);
            
            // B. Did the receipt contain the correct data?
            // (Since it returns an anonymous object, we check it dynamically)
            var responseData = okResult.Value;
            Assert.NotNull(responseData);
            
            // We use reflection to grab the "orderId" property from the anonymous return object
            var orderIdProperty = responseData.GetType().GetProperty("orderId");
            var returnedOrderId = orderIdProperty?.GetValue(responseData, null);
            
            Assert.Equal(100, returnedOrderId); 
        }
    }
}