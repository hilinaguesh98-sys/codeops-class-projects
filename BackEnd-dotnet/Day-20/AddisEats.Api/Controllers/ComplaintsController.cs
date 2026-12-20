using AddisEats.Api.AI;
using AddisEats.Api.Data;
using AddisEats.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

[ApiController]
[Route("api/v1/orders")]
[Authorize]
public sealed class ComplaintsController(AddisEatsStore store, IAiClient ai) : ControllerBase
{
    [HttpPost("{id:int}/complaints")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Add(int id, [FromBody] ComplaintRequest request)
    {
        var order = store.Orders.FirstOrDefault(x => x.Id == id);
        if (order is null)
            return NotFound(new Error("ORDER_NOT_FOUND", "Order was not found."));
        if (order.CustomerId != User.FindFirst("sub")?.Value)
            return Forbid();

        order.Complaint = request.Text;
        await ai.ClassifyComplaintAsync(request.Text, HttpContext.RequestAborted);
        return StatusCode(StatusCodes.Status201Created, new { orderId = id, stored = true });
    }
}
