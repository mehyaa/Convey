using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace Convey.WebApi.Tests
{
    public class ExtensionsTests
    {
        [Fact]
        public void AddWebApi_Should_Register_Services()
        {
            // Arrange
            var services = new ServiceCollection();
            var configuration = new ConfigurationBuilder().Build();
            var builder = ConveyBuilder.Create(services, configuration);

            // Act
            builder.AddWebApi();

            // Assert
            services.ShouldContain(s => s.ServiceType == typeof(WebApiOptions));
        }

        [Fact]
        public async Task ReadJsonAsync_Should_Run_Async_Validation()
        {
            var services = new ServiceCollection();
            var configuration = new ConfigurationBuilder().Build();
            var builder = ConveyBuilder.Create(services, configuration);
            builder.AddWebApi();

            using var serviceProvider = services.BuildServiceProvider();
            var httpContext = new DefaultHttpContext
            {
                RequestServices = serviceProvider
            };
            httpContext.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes("{}"));
            httpContext.Response.Body = new MemoryStream();

            var request = await httpContext.ReadJsonAsync<AsyncValidationRequest>();

            request.ShouldBeNull();
            httpContext.Response.StatusCode.ShouldBe(StatusCodes.Status400BadRequest);
        }

        [RejectAsyncValidation]
        private sealed class AsyncValidationRequest
        {
        }

        private sealed class RejectAsyncValidationAttribute : AsyncValidationAttribute
        {
            protected override ValidationResult IsValid(object value, ValidationContext validationContext)
                => ValidationResult.Success;

            protected override Task<ValidationResult> IsValidAsync(
                object value,
                ValidationContext validationContext,
                CancellationToken cancellationToken)
                => Task.FromResult(new ValidationResult("Request was rejected."));
        }
    }
}
