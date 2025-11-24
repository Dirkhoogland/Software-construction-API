using Xunit;
using Microsoft.EntityFrameworkCore;
using Mobypark_api_v2.Controllers;
using Mobypark_api_v2.Data;
using Mobypark_api_v2.Models;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Threading.Tasks;
using FluentAssertions;
using System.Reflection;
using Microsoft.EntityFrameworkCore.Query;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.DependencyInjection;
using System.Net.Http.Json;
using System.Net;
using System.Text.Json;


namespace Example
{
    public class intergration_UnAutorized : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly HttpClient _client;
        private readonly CustomWebApplicationFactory _factory;

        public intergration_UnAutorized(CustomWebApplicationFactory factory)
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            _factory = factory;
            _client = factory.CreateClient();
        }
        [Fact]
        public async Task Profile_Put()
        {
            // Arrange
            var updateUserDataPayload = new
            {
                Username = "SuperMario",
                Password = "Mushroom",
                Name = "Mario"
            };

            // Act
            var updateResponse = await _client.PutAsJsonAsync("profile", updateUserDataPayload);

            // Assert
            updateResponse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }
        [Fact]
        public async Task Profile_Get()
        {
            // Arrange
            
            // Act
            var response = await _client.GetAsync("profile");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }
        [Fact]
        public async Task Logout_Get()
        {
            // Arrange
            
            // Act
            var response = await _client.GetAsync("logout");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }
    }
}
