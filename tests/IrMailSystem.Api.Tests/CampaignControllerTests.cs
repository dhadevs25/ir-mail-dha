using System.Threading;
using System.Threading.Tasks;
using Moq;
using Xunit;
using IrMailSystem.Api.Controllers.Campaigns;
using IrMailSystem.Shared.Services.Campaigns;
using IrMailSystem.Shared.Models.Campaigns;
using IrMailSystem.Shared.Models;

namespace IrMailSystem.Api.Tests
{
    public class CampaignControllerTests
    {
        [Fact]
        public async Task CancelSchedule_Should_Clear_ScheduledJobId_And_UpdateCampaign()
        {
            // Arrange
            var mockCampaignService = new Mock<ICampaignService>();
            var mockExecutionService = new Mock<IExecutionService>();
            var mockBackgroundJobClient = new Mock<Hangfire.IBackgroundJobClient>();

            var existing = new CampaignResponse
            {
                Id = 42,
                CampaignName = "Test",
                ScheduledJobId = "job-123",
                IsScheduled = true
            };

            mockCampaignService.Setup(s => s.GetByIdAsync(42)).ReturnsAsync(existing);
            mockCampaignService.Setup(s => s.UpdateAsync(It.IsAny<CampaignUpdateRequest>()))
                .ReturnsAsync((CampaignUpdateRequest req) => new CampaignResponse { Id = req.Id ?? 0, CampaignName = req.CampaignName, IsScheduled = req.IsScheduled });

            var controller = new CampaignController(mockCampaignService.Object, mockExecutionService.Object, mockBackgroundJobClient.Object);

            // Act
            var result = await controller.CancelSchedule(42, CancellationToken.None);

            // Assert: ensure UpdateAsync was called and ScheduledJobId cleared
            mockCampaignService.Verify(s => s.UpdateAsync(It.Is<CampaignUpdateRequest>(r => r.Id == 42 && r.IsScheduled == false && r.ScheduledJobId == null)), Times.Once);
        }
    }
}
