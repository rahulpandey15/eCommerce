using System.Security.Claims;
using eCommerce.API.Sagas;
using eCommerce.Infrastructure.Persistence.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace eCommerce.API.Controllers
{
    [Route("api/saga/orders")]
    [ApiController]
    [Authorize]
    public class SagaOrderController(
        OrderSagaOrchestrator orchestrator,
        OrderSagaStore store,
        AppDbContext dbContext) : ControllerBase
    {
        [HttpPost]
        public async Task<IActionResult> Post(OrderSagaRequest request)
        {
            var email = User.FindFirstValue(ClaimTypes.Email);
            var userId = await dbContext.Users
                .Where(u => u.Email == email)
                .Select(u => (int?)u.Id)
                .FirstOrDefaultAsync();

            if (userId is null) return Unauthorized();

            var saga = await orchestrator.RunAsync(
                new OrderSagaState { UserId = userId.Value, Items = request.Items },
                request.FailAt);

            return saga.Status == SagaStatus.Completed
                ? Ok(saga)
                : UnprocessableEntity(saga);
        }

        [HttpGet("{sagaId:guid}")]
        public async Task<IActionResult> Get(Guid sagaId)
        {
            var saga = await store.FindAsync(sagaId);
            return saga is null ? NotFound() : Ok(saga);
        }
    }
}
