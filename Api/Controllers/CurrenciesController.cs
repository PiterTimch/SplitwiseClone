namespace SplitwiseClone.Api.Controllers;

using Microsoft.AspNetCore.Mvc;
using SplitwiseClone.Application.DTOs.Currencies;
using SplitwiseClone.Application.Interfaces;

[ApiController]
[Route("api/currencies")]
public sealed class CurrenciesController(ICurrencyService currencyService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CurrencyDto>>> GetAll(CancellationToken cancellationToken) =>
        Ok(await currencyService.GetAllAsync(cancellationToken));

    [HttpPost("convert")]
    public async Task<ActionResult<CurrencyConversionDto>> Convert(
        [FromBody] ConvertCurrencyDto dto,
        CancellationToken cancellationToken) =>
        Ok(await currencyService.ConvertAsync(dto, cancellationToken));
}
