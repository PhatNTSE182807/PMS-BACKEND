using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PMS.Application.Models;
using PMS.Application.Models.Operations;
using PMS.Application.Models.ParkingLot;
using PMS.Application.Services;
using PMS.Application.Services.Impl;

namespace PMS.API.Controllers;

/// <summary>Manager decisions on reservations and sessions of the lots they manage.</summary>
[Route("api/manager")]
[Authorize(Roles = "Manager,Admin")]
public class ManagerOperationsController(
    IReservationService reservationService,
    IParkingLotService parkingLots,
    LotScopeService lotScope,
    CashDrawerService cashDrawers) : ApiController
{
    /// <summary>Staff cash closes of the lot: waiting for confirmation by default, or one status.</summary>
    [HttpGet("lots/{lotId:int}/cash-closes")]
    public async Task<IActionResult> GetCashClosesAsync(int lotId, [FromQuery] string status = null) =>
        Ok(ApiResult<IReadOnlyList<CashDrawerModel>>.Success(await cashDrawers.GetForLotAsync(lotId, status)));

    /// <summary>Confirms a Staff cash close (never one's own); a difference needs a note.</summary>
    [HttpPost("cash-closes/{id:long}/confirm")]
    public async Task<IActionResult> ConfirmCashCloseAsync(long id, [FromBody] ConfirmCashCloseModel model) =>
        Ok(ApiResult<CashDrawerModel>.Success(await cashDrawers.ConfirmAsync(id, model)));

    /// <summary>Staff requests for more banknotes in their drawer: waiting ones by default, or one status.</summary>
    [HttpGet("lots/{lotId:int}/cash-top-ups")]
    public async Task<IActionResult> GetCashTopUpsAsync(int lotId, [FromQuery] string status = null) =>
        Ok(ApiResult<IReadOnlyList<CashTopUpModel>>.Success(await cashDrawers.GetTopUpsForLotAsync(lotId, status)));

    /// <summary>Approves a request: the banknotes count as cash put into the Staff's open drawer.</summary>
    [HttpPost("cash-top-ups/{id:long}/approve")]
    public async Task<IActionResult> ApproveCashTopUpAsync(long id, [FromBody] DecideCashTopUpModel model) =>
        Ok(ApiResult<CashTopUpModel>.Success(await cashDrawers.ApproveTopUpAsync(id, model)));

    /// <summary>Rejects a request with a reason the Staff sees.</summary>
    [HttpPost("cash-top-ups/{id:long}/reject")]
    public async Task<IActionResult> RejectCashTopUpAsync(long id, [FromBody] DecideCashTopUpModel model) =>
        Ok(ApiResult<CashTopUpModel>.Success(await cashDrawers.RejectTopUpAsync(id, model)));

    /// <summary>Live occupied and free bays of a lot the Manager runs: in total, per vehicle family and per zone.</summary>
    [HttpGet("lots/{lotId:int}/occupancy")]
    public async Task<IActionResult> GetOccupancyAsync(int lotId)
    {
        await lotScope.EnsureCanManageAsync(lotId);
        return Ok(ApiResult<LotOccupancyModel>.Success(await parkingLots.GetOccupancyAsync(lotId)));
    }

    /// <summary>Reservations of a lot, filtered by status and arrival time range.</summary>
    [HttpGet("lots/{lotId:int}/reservations")]
    public async Task<IActionResult> GetReservationsAsync(int lotId, [FromQuery] string status = null, [FromQuery] DateTime? from = null, [FromQuery] DateTime? to = null) =>
        Ok(ApiResult<IReadOnlyList<ReservationResponseModel>>.Success(await reservationService.GetForLotAsync(lotId, status, from?.ToUniversalTime(), to?.ToUniversalTime())));
}
