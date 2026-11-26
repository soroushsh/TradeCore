using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Serialization;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using TradeCore.Application.Risk;
using TradeCore.Application.Precision;
using TradeCore.Domain;
using TradeCore.Infrastructure.Persistence;

namespace TradeCore.Api;

public sealed record UserRiskLimits([property: JsonRequired] decimal MaxRiskPercent, [property: JsonRequired] decimal MaxRiskUsdt, [property: JsonRequired] decimal MaxLeverage, [property: JsonRequired] decimal MaxDailyLoss, [property: JsonRequired] decimal MaxOpenRisk, [property: JsonRequired] int MaxPositions, [property: JsonRequired] decimal MaxExposure, [property: JsonRequired] decimal MinAvailableMargin, [property: JsonRequired] decimal MaxPositionNotional);
public sealed record RiskProfileInput([property: JsonRequired] string? Name, [property: JsonRequired] RiskMode Mode, [property: JsonRequired] decimal Risk, [property: JsonRequired] decimal Leverage, [property: JsonRequired] UserRiskLimits? Limits, Guid? Version = null, Guid? ExchangeAccountId = null);
public sealed record PolicyUpdate(RiskPolicy? Policy, Guid? Version);
public sealed record RiskPreviewInput([property: JsonRequired] Guid RiskProfileId, Guid? SignalSourceId, [property: JsonRequired] TradeDirection Direction, decimal? ChannelRisk, decimal? ChannelLeverage, [property: JsonRequired] decimal EntryPrice, [property: JsonRequired] decimal StopPrice, [property: JsonRequired] decimal EntryFeeRate, [property: JsonRequired] decimal ExitFeeRate, [property: JsonRequired] decimal SlippageRate, [property: JsonRequired] MarginMode MarginMode, [property: JsonRequired] ContractSpec? Contract, [property: JsonRequired] AccountState? Account, decimal? CustomUserRisk = null, Guid? ExchangeAccountId = null);

public sealed class RiskProfileInputValidator : AbstractValidator<RiskProfileInput>
{
    private const decimal Maximum = 999999999999999999m;
    public RiskProfileInputValidator() => RuleFor(x => x).Must(Valid);
    private static bool Valid(RiskProfileInput x)
    {
        if (x.Limits is not { } l || string.IsNullOrWhiteSpace(x.Name) || x.Name.Trim().Length > 100 || x.Mode is RiskMode.Unknown || !Enum.IsDefined(x.Mode)) return false;
        if (x.Risk <= 0 || x.Leverage <= 0 || l.MaxRiskPercent <= 0 || l.MaxRiskPercent > 100 || l.MaxRiskUsdt <= 0 || l.MaxLeverage <= 0 || l.MaxDailyLoss <= 0 || l.MaxOpenRisk <= 0 || l.MaxPositions <= 0 || l.MaxExposure <= 0 || l.MinAvailableMargin < 0 || l.MaxPositionNotional <= 0) return false;
        if (x.Leverage > l.MaxLeverage || (x.Mode == RiskMode.FixedUsdt ? x.Risk > l.MaxRiskUsdt : x.Risk > l.MaxRiskPercent || decimal.Round(x.Risk, 4) != x.Risk)) return false;
        return new[] { x.Risk, x.Leverage, l.MaxRiskPercent, l.MaxRiskUsdt, l.MaxLeverage, l.MaxDailyLoss, l.MaxOpenRisk, l.MaxExposure, l.MinAvailableMargin, l.MaxPositionNotional }.All(v => v <= Maximum && decimal.Round(v, 10) == v);
    }
}

public static class RiskEndpoints
{
    public static void MapRiskEndpoints(this WebApplication app)
    {
        var risk = app.MapGroup("/api/v1/risk").RequireAuthorization("AuthenticatedUser");
        risk.MapGet("/profiles", ListProfiles);
        risk.MapGet("/profiles/{id:guid}", GetProfile);
        risk.MapPost("/profiles", CreateProfile);
        risk.MapPut("/profiles/{id:guid}", UpdateProfile);
        risk.MapGet("/sources/{id:guid}/policy", GetPolicy);
        risk.MapPut("/sources/{id:guid}/policy", SetPolicy);
        risk.MapPost("/preview", Preview);
    }
    private static Guid Id(ClaimsPrincipal principal) => Guid.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private static IResult Error(IStringLocalizer<Messages> text, string key, int status) => Results.Json(new { error = text[key].Value }, statusCode: status);
    private static object ToDto(RiskProfile p) => new { p.Id, p.Name, p.Mode, p.Version, p.ExchangeAccountId, risk = p.Mode == nameof(RiskMode.FixedUsdt) ? p.FixedRiskUsdt : p.RiskPercent, p.Leverage, limits = new UserRiskLimits(p.MaxRiskPercent,p.MaxRiskUsdt,p.MaxLeverage,p.MaxDailyLoss,p.MaxOpenRisk,p.MaxPositions,p.MaxExposure,p.MinAvailableMargin,p.MaxPositionNotional), p.CreatedAtUtc };
    private static void Assign(RiskProfile p, RiskProfileInput x)
    {
        var l=x.Limits!; p.ExchangeAccountId=x.ExchangeAccountId; p.Name=x.Name!.Trim(); p.Mode=x.Mode.ToString(); p.RiskPercent=x.Mode == RiskMode.FixedUsdt ? 0m : x.Risk; p.FixedRiskUsdt=x.Mode == RiskMode.FixedUsdt ? x.Risk : 0m; p.Leverage=x.Leverage;
        p.MaxRiskPercent=l.MaxRiskPercent; p.MaxRiskUsdt=l.MaxRiskUsdt; p.MaxLeverage=l.MaxLeverage; p.MaxDailyLoss=l.MaxDailyLoss; p.MaxOpenRisk=l.MaxOpenRisk; p.MaxPositions=l.MaxPositions; p.MaxExposure=l.MaxExposure; p.MinAvailableMargin=l.MinAvailableMargin; p.MaxPositionNotional=l.MaxPositionNotional;
    }
    private static async Task<IResult> ListProfiles(ClaimsPrincipal user, TradeCoreDbContext db, CancellationToken ct) => Results.Ok((await db.RiskProfiles.AsNoTracking().Where(x=>x.UserId==Id(user)).OrderBy(x=>x.Name).ToListAsync(ct)).Select(ToDto));
    private static async Task<IResult> GetProfile(Guid id, ClaimsPrincipal user, TradeCoreDbContext db, IStringLocalizer<Messages> text, CancellationToken ct)
    { var p=await db.RiskProfiles.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id && x.UserId==Id(user),ct); return p is null ? Error(text,"NotFound",404) : Results.Ok(ToDto(p)); }
    private static async Task<IResult> CreateProfile(RiskProfileInput input, IValidator<RiskProfileInput> validator, ClaimsPrincipal user, TradeCoreDbContext db, IStringLocalizer<Messages> text, CancellationToken ct)
    {
        if (!(await validator.ValidateAsync(input,ct)).IsValid) return Error(text,"InvalidRiskProfile",400);
        var owner=Id(user); if (input.ExchangeAccountId is Guid accountId && !await db.ExchangeAccounts.AnyAsync(x=>x.Id==accountId && x.UserId==owner,ct)) return Error(text,"NotFound",404); var name=input.Name!.Trim();
        if (await db.RiskProfiles.AnyAsync(x=>x.UserId==owner && x.Name==name,ct)) return Error(text,"InvalidRiskProfile",400);
        var p=new RiskProfile { Id=Guid.NewGuid(), UserId=owner, CreatedAtUtc=DateTime.UtcNow, Version=Guid.NewGuid() }; Assign(p,input); db.RiskProfiles.Add(p);
        try { await db.SaveChangesAsync(ct); } catch (DbUpdateException ex) when (ex.InnerException is Npgsql.PostgresException { SqlState: Npgsql.PostgresErrorCodes.UniqueViolation }) { return Error(text,"InvalidRiskProfile",400); }
        return Results.Created($"/api/v1/risk/profiles/{p.Id}",ToDto(p));
    }
    private static async Task<IResult> UpdateProfile(Guid id, RiskProfileInput input, IValidator<RiskProfileInput> validator, ClaimsPrincipal user, TradeCoreDbContext db, IStringLocalizer<Messages> text, CancellationToken ct)
    {
        if (!(await validator.ValidateAsync(input,ct)).IsValid) return Error(text,"InvalidRiskProfile",400);
        var owner=Id(user); var p=await db.RiskProfiles.SingleOrDefaultAsync(x=>x.Id==id && x.UserId==owner,ct); if (p is null) return Error(text,"NotFound",404);
        if (input.Version is null || input.Version != p.Version) return Error(text,"RiskProfileConflict",409);
        if (input.ExchangeAccountId is Guid accountId && !await db.ExchangeAccounts.AnyAsync(x=>x.Id==accountId && x.UserId==owner,ct)) return Error(text,"NotFound",404);
        var name=input.Name!.Trim(); if (await db.RiskProfiles.AnyAsync(x=>x.UserId==owner && x.Id!=id && x.Name==name,ct)) return Error(text,"InvalidRiskProfile",400);
        Assign(p,input); p.Version=Guid.NewGuid(); try { await db.SaveChangesAsync(ct); } catch (DbUpdateConcurrencyException) { return Error(text,"RiskProfileConflict",409); } catch (DbUpdateException ex) when (ex.InnerException is Npgsql.PostgresException { SqlState: Npgsql.PostgresErrorCodes.UniqueViolation }) { return Error(text,"InvalidRiskProfile",400); } return Results.Ok(ToDto(p));
    }
    private static RiskPolicy? ReadPolicy(SignalExecutionPolicy p)
    {
        ValueSource Source(string s) => s switch { "USER_SETTINGS"=>ValueSource.UserSettings, "CHANNEL_SETTINGS"=>ValueSource.ChannelSettings, _=>ValueSource.Unknown };
        MissingValueBehavior Missing(string s) => s switch { "USER_SETTINGS"=>MissingValueBehavior.UseUserValue, "REJECT"=>MissingValueBehavior.Reject, _=>MissingValueBehavior.Unknown };
        ExcessValueBehavior Excess(string s) => s switch { "REJECT"=>ExcessValueBehavior.Reject, "CAP_TO_USER_MAXIMUM"=>ExcessValueBehavior.CapToUserMaximum, _=>ExcessValueBehavior.Unknown };
        var policy=new RiskPolicy(Source(p.RiskPolicy),Source(p.LeveragePolicy),Missing(p.MissingRisk),Missing(p.MissingLeverage),Excess(p.ExcessRisk),Excess(p.ExcessLeverage),p.Approval switch { "AUTOMATIC"=>ApprovalMode.Automatic,"MANUAL_CONFIRMATION"=>ApprovalMode.ManualConfirmation,_=>ApprovalMode.Unknown });
        return ValidPolicy(policy) ? policy : null;
    }
    private static bool ValidPolicy(RiskPolicy p) => p.RiskSource is ValueSource.UserSettings or ValueSource.ChannelSettings && p.LeverageSource is ValueSource.UserSettings or ValueSource.ChannelSettings && p.MissingRisk is MissingValueBehavior.UseUserValue or MissingValueBehavior.Reject && p.MissingLeverage is MissingValueBehavior.UseUserValue or MissingValueBehavior.Reject && p.ExcessRisk is ExcessValueBehavior.Reject or ExcessValueBehavior.CapToUserMaximum && p.ExcessLeverage is ExcessValueBehavior.Reject or ExcessValueBehavior.CapToUserMaximum && p.Approval is ApprovalMode.Automatic or ApprovalMode.ManualConfirmation;
    private static async Task<IResult> GetPolicy(Guid id, ClaimsPrincipal user, TradeCoreDbContext db, IStringLocalizer<Messages> text, CancellationToken ct)
    {
        var owner=Id(user); if (!await db.SignalSources.AnyAsync(x=>x.Id==id && x.UserId==owner,ct)) return Error(text,"NotFound",404);
        var stored=await db.SignalExecutionPolicies.AsNoTracking().SingleOrDefaultAsync(x=>x.SignalSourceId==id && x.UserId==owner,ct);
        var policy=stored is null ? new RiskPolicy() : ReadPolicy(stored); return policy is null ? Error(text,"InvalidRiskPolicy",409) : Results.Ok(new { policy, version=stored?.Version });
    }
    private static async Task<IResult> SetPolicy(Guid id, PolicyUpdate input, ClaimsPrincipal user, TradeCoreDbContext db, IStringLocalizer<Messages> text, CancellationToken ct)
    {
        var policy=input.Policy; if (policy is null || !ValidPolicy(policy)) return Error(text,"InvalidRiskPolicy",400);
        var owner=Id(user); if (!await db.SignalSources.AnyAsync(x=>x.Id==id && x.UserId==owner,ct)) return Error(text,"NotFound",404);
        var p=await db.SignalExecutionPolicies.SingleOrDefaultAsync(x=>x.SignalSourceId==id && x.UserId==owner,ct);
        if (p is null) { if (input.Version is not null) return Error(text,"RiskProfileConflict",409); p=new SignalExecutionPolicy { Id=Guid.NewGuid(), UserId=owner, SignalSourceId=id }; db.SignalExecutionPolicies.Add(p); }
        else if (input.Version is null || input.Version != p.Version) return Error(text,"RiskProfileConflict",409);
        p.RiskPolicy=policy.RiskSource==ValueSource.UserSettings ? "USER_SETTINGS" : "CHANNEL_SETTINGS"; p.LeveragePolicy=policy.LeverageSource==ValueSource.UserSettings ? "USER_SETTINGS" : "CHANNEL_SETTINGS";
        p.MissingRisk=policy.MissingRisk==MissingValueBehavior.UseUserValue ? "USER_SETTINGS" : "REJECT"; p.MissingLeverage=policy.MissingLeverage==MissingValueBehavior.UseUserValue ? "USER_SETTINGS" : "REJECT";
        p.ExcessRisk=policy.ExcessRisk==ExcessValueBehavior.Reject ? "REJECT" : "CAP_TO_USER_MAXIMUM"; p.ExcessLeverage=policy.ExcessLeverage==ExcessValueBehavior.Reject ? "REJECT" : "CAP_TO_USER_MAXIMUM"; p.Approval=policy.Approval==ApprovalMode.Automatic ? "AUTOMATIC" : "MANUAL_CONFIRMATION";
        p.Version=Guid.NewGuid(); try { await db.SaveChangesAsync(ct); } catch (DbUpdateConcurrencyException) { return Error(text,"RiskProfileConflict",409); } catch (DbUpdateException ex) when (ex.InnerException is Npgsql.PostgresException { SqlState: Npgsql.PostgresErrorCodes.UniqueViolation }) { return Error(text,"RiskProfileConflict",409); } return Results.Ok(new { policy, p.Version });
    }
    private static SystemRiskLimits? ReadSystemLimits(IConfiguration config)
    {
        bool Read(string key, out decimal value) => DecimalPrecision.TryParseExact(config["Risk:System:"+key], out value);
        if (!Read("MaxRiskPercent",out var percent) || percent<=0 || percent>100 || !Read("MaxRiskUsdt",out var amount) || amount<=0 || !Read("MaxLeverage",out var leverage) || leverage<=0 || !Read("MaxDailyLoss",out var daily) || daily<=0 || !Read("MaxOpenRisk",out var openRisk) || openRisk<=0 || !int.TryParse(config["Risk:System:MaxPositions"],NumberStyles.Integer,CultureInfo.InvariantCulture,out var positions) || positions<=0 || !Read("MaxExposure",out var exposure) || exposure<=0 || !Read("MinAvailableMargin",out var reserve) || reserve<0 || !Read("MaxPositionNotional",out var notional) || notional<=0) return null;
        return new(percent,amount,leverage,daily,openRisk,positions,exposure,reserve,notional);
    }
    private static async Task<IResult> Preview(RiskPreviewInput input, ClaimsPrincipal user, TradeCoreDbContext db, IConfiguration config, IRiskCalculator calculator, IStringLocalizer<Messages> text, CancellationToken ct)
    {
        var owner=Id(user); var p=await db.RiskProfiles.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==input.RiskProfileId && x.UserId==owner,ct); if (p is null) return Error(text,"NotFound",404);
        if (input.ExchangeAccountId is Guid accountId && !await db.ExchangeAccounts.AnyAsync(x=>x.Id==accountId && x.UserId==owner,ct)) return Error(text,"NotFound",404);
        if (p.ExchangeAccountId is not null && p.ExchangeAccountId != input.ExchangeAccountId) return Error(text,"InvalidRiskProfile",400);
        if (input.Contract is null || input.Account is null || !Enum.TryParse<RiskMode>(p.Mode, out var mode) || mode==RiskMode.Unknown) return Error(text,"InvalidRiskProfile",400);
        var system=ReadSystemLimits(config); if (system is null) return Error(text,"RiskSystemLimitsMissing",503);
        var policy=new RiskPolicy();
        if (input.SignalSourceId is Guid source) {
            if (!await db.SignalSources.AnyAsync(x=>x.Id==source && x.UserId==owner,ct)) return Error(text,"NotFound",404);
            var stored=await db.SignalExecutionPolicies.AsNoTracking().SingleOrDefaultAsync(x=>x.SignalSourceId==source && x.UserId==owner,ct);
            if (stored is not null) { var parsed=ReadPolicy(stored); if (parsed is null) return Error(text,"InvalidRiskPolicy",409); policy=parsed; }
        }
        var limits=new RiskLimits(p.MaxRiskPercent,p.MaxRiskUsdt,p.MaxLeverage,p.MaxDailyLoss,p.MaxOpenRisk,p.MaxPositions,p.MaxExposure,p.MinAvailableMargin,p.MaxPositionNotional,system);
        var request=new RiskRequest(input.Direction,mode,mode==RiskMode.FixedUsdt?p.FixedRiskUsdt:p.RiskPercent,input.ChannelRisk,p.Leverage,input.ChannelLeverage,input.EntryPrice,input.StopPrice,input.EntryFeeRate,input.ExitFeeRate,input.SlippageRate,input.MarginMode,policy,input.Contract,limits,input.Account,input.CustomUserRisk);
        var decision=calculator.Preview(request);
        db.RiskDecisionRecords.Add(new RiskDecisionRecord { Id=Guid.NewGuid(), UserId=owner, RiskProfileId=p.Id, CreatedAtUtc=DateTime.UtcNow, DecisionJson=JsonSerializer.Serialize(new { hypothetical = true, request, decision }) }); await db.SaveChangesAsync(ct);
        return Results.Ok(new { hypothetical=true, executionAllowed=false, decision, explanations=decision.Reasons.Select(code=>new { code, message=text["RiskReason_"+code].Value }), adjustments=decision.Adjustments.Select(code=>new { code, message=text["RiskAdjustment_"+code].Value }) });
    }
}









