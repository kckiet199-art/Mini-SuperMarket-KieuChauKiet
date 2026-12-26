using Microsoft.Data.SqlClient;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;


using MiniSupermarket.API.Services;

namespace MiniSupermarket.API.Controllers;

[ApiController]
[Authorize]
[Route("api/orders")]
public sealed class OrdersController(PosCheckoutService checkout, ILogger<OrdersController> logger) : ControllerBase
{
    [HttpPost("checkout")]
    [HttpPost("/api/checkout")]
    [Authorize(Roles = "Admin,Cashier")]
    public Task<IActionResult> Checkout(CheckoutInput input, CancellationToken cancellationToken) =>
        RunTransactionAsync(async () => Ok(await checkout.CheckoutAsync(input, User.Identity!.Name!, cancellationToken)));

    [HttpDelete("/api/checkout/cancel/{saleId:guid}")]
    [Authorize(Roles = "Admin")]
    public Task<IActionResult> Cancel(Guid saleId, CancellationToken cancellationToken) =>
        RunTransactionAsync(async () =>
        {
            await checkout.CancelAsync(saleId, cancellationToken);
            return Ok(new { success = true, saleId, message = "Đã hủy hóa đơn và hoàn tồn kho." });
        });

    private async Task<IActionResult> RunTransactionAsync(Func<Task<IActionResult>> action)
    {
        try
        {
            return await action();
        }
        catch (CheckoutException ex)
        {
            return StatusCode(ex.StatusCode, new { success = false, message = ex.Message });
        }
        catch (SqlException ex) when (ex.Number is 1205 or 1222)
        {
            return Conflict(new { success = false, message = "Dữ liệu đang được cập nhật. Hãy thử lại với cùng mã giao dịch." });
        }
        catch (SqlException ex)
        {
            logger.LogError(ex, "Không thể hoàn thành giao dịch POS.");
            return StatusCode(500, new { success = false, message = "Không thể xác nhận kết quả giao dịch. Hãy thử lại với cùng mã giao dịch." });
        }
    }
}
