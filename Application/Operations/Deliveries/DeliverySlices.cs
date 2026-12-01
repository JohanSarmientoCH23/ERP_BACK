using ErpMinero.Application.Common;
using ErpMinero.Application.Common.Interfaces;
using ErpMinero.Domain.Common;
using ErpMinero.Domain.Operations;
using FluentValidation;
using Mediator;

namespace ErpMinero.Application.Operations.Deliveries;

public sealed record XrfReadingResult(
    Guid Id,
    Guid DeliveryId,
    short ReadingOrder,
    decimal AuPct,
    decimal AgPct,
    decimal CuPct,
    bool IsAnomaly,
    Guid RecordedBy,
    DateTimeOffset RecordedAt);

public sealed record DeliveryDetailResult(
    Guid Id,
    Guid CompanyId,
    Guid SupplierId,
    string SupplierLegalName,
    string SupplierDocumentNumber,
    decimal WetWeightG,
    decimal DryWeightG,
    decimal? CalculatedPurity,
    decimal? FinalPurity,
    DeliveryMethod Method,
    DeliveryStatus Status,
    Guid? ApprovedBy,
    DateTimeOffset? ApprovedAt,
    Guid CreatedBy,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<XrfReadingResult> XrfReadings);

internal static class DeliveryMappingExtensions
{
    public static DeliveryDetailResult ToDetailResult(this Delivery delivery)
    {
        var readings = delivery.XrfReadings
            .OrderBy(r => r.ReadingOrder)
            .Select(r => new XrfReadingResult(
                r.Id,
                r.DeliveryId,
                r.ReadingOrder,
                r.AuPct,
                r.AgPct,
                r.CuPct,
                r.IsAnomaly,
                r.RecordedBy,
                r.RecordedAt))
            .ToList();

        return new DeliveryDetailResult(
            delivery.Id,
            delivery.CompanyId,
            delivery.SupplierId,
            delivery.Supplier?.Party?.LegalName ?? string.Empty,
            delivery.Supplier?.Party?.DocumentNumber ?? string.Empty,
            delivery.WetWeightG,
            delivery.DryWeightG,
            delivery.CalculatedPurity,
            delivery.FinalPurity,
            delivery.Method,
            delivery.Status,
            delivery.ApprovedBy,
            delivery.ApprovedAt,
            delivery.CreatedBy,
            delivery.CreatedAt,
            delivery.UpdatedAt,
            readings);
    }
}

public sealed record CreateDeliveryCommand(
    Guid SupplierId,
    decimal WetWeightG,
    decimal DryWeightG,
    DeliveryMethod Method) : ICommand<DeliveryDetailResult>;

public sealed class CreateDeliveryValidator : AbstractValidator<CreateDeliveryCommand>
{
    public CreateDeliveryValidator()
    {
        RuleFor(x => x.SupplierId).NotEmpty();
        RuleFor(x => x.WetWeightG).GreaterThan(0m);
        RuleFor(x => x.DryWeightG)
            .GreaterThan(0m)
            .LessThanOrEqualTo(x => x.WetWeightG)
            .WithMessage("Dry weight must be greater than 0 and less than or equal to wet weight.");
        RuleFor(x => x.Method).IsInEnum();
    }
}

public sealed class CreateDeliveryHandler(
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser) : ICommandHandler<CreateDeliveryCommand, DeliveryDetailResult>
{
    public async ValueTask<DeliveryDetailResult> Handle(CreateDeliveryCommand command, CancellationToken ct)
    {
        var companyId = TenantGuard.RequireCompanyId(currentUser);
        var userId = TenantGuard.RequireUserId(currentUser);

        var supplier = await unitOfWork.Suppliers.GetByIdWithPartyAsync(command.SupplierId, ct)
            ?? throw DomainException.NotFound("supplier.not_found", $"Supplier '{command.SupplierId}' was not found.");

        TenantGuard.EnsureSameCompany(currentUser, supplier.CompanyId);
        if (!supplier.IsActive)
        {
            throw DomainException.Validation("supplier.inactive", "Cannot register deliveries for an inactive supplier.");
        }

        var delivery = Delivery.Create(
            companyId,
            supplier.Id,
            command.WetWeightG,
            command.DryWeightG,
            command.Method,
            userId);

        await unitOfWork.Deliveries.AddAsync(delivery, ct);
        await unitOfWork.SaveChangesAsync(ct);

        var reloaded = await unitOfWork.Deliveries.GetByIdWithDetailsAsync(delivery.Id, ct)
            ?? throw DomainException.NotFound("delivery.not_found", "Created delivery could not be loaded.");

        return reloaded.ToDetailResult();
    }
}

public sealed record GetDeliveriesQuery(
    Guid? SupplierId = null,
    DeliveryStatus? Status = null,
    DeliveryMethod? Method = null,
    DateTimeOffset? FromDate = null,
    DateTimeOffset? ToDate = null) : IQuery<IReadOnlyList<DeliveryDetailResult>>;

public sealed class GetDeliveriesHandler(
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser) : IQueryHandler<GetDeliveriesQuery, IReadOnlyList<DeliveryDetailResult>>
{
    public async ValueTask<IReadOnlyList<DeliveryDetailResult>> Handle(GetDeliveriesQuery query, CancellationToken ct)
    {
        var companyId = TenantGuard.RequireCompanyId(currentUser);
        var deliveries = await unitOfWork.Deliveries.ListByCompanyAsync(
            companyId,
            query.SupplierId,
            query.Status,
            query.Method,
            query.FromDate,
            query.ToDate,
            ct);

        return deliveries.Select(d => d.ToDetailResult()).ToList();
    }
}

public sealed record GetDeliveryByIdQuery(Guid DeliveryId) : IQuery<DeliveryDetailResult>;

public sealed class GetDeliveryByIdHandler(
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser) : IQueryHandler<GetDeliveryByIdQuery, DeliveryDetailResult>
{
    public async ValueTask<DeliveryDetailResult> Handle(GetDeliveryByIdQuery query, CancellationToken ct)
    {
        var delivery = await unitOfWork.Deliveries.GetByIdWithDetailsAsync(query.DeliveryId, ct)
            ?? throw DomainException.NotFound("delivery.not_found", $"Delivery '{query.DeliveryId}' was not found.");

        TenantGuard.EnsureSameCompany(currentUser, delivery.CompanyId);
        return delivery.ToDetailResult();
    }
}

public sealed record RecordXrfReadingCommand(
    Guid DeliveryId,
    decimal AuPct,
    decimal AgPct = 0m,
    decimal CuPct = 0m,
    decimal? AnomalyTolerancePct = null) : ICommand<DeliveryDetailResult>;

public sealed class RecordXrfReadingValidator : AbstractValidator<RecordXrfReadingCommand>
{
    public RecordXrfReadingValidator()
    {
        RuleFor(x => x.DeliveryId).NotEmpty();
        RuleFor(x => x.AuPct).InclusiveBetween(0m, 100m);
        RuleFor(x => x.AgPct).InclusiveBetween(0m, 100m);
        RuleFor(x => x.CuPct).InclusiveBetween(0m, 100m);
        RuleFor(x => x.AnomalyTolerancePct)
            .GreaterThanOrEqualTo(0m)
            .When(x => x.AnomalyTolerancePct.HasValue);
    }
}

public sealed class RecordXrfReadingHandler(
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser) : ICommandHandler<RecordXrfReadingCommand, DeliveryDetailResult>
{
    public async ValueTask<DeliveryDetailResult> Handle(RecordXrfReadingCommand command, CancellationToken ct)
    {
        var userId = TenantGuard.RequireUserId(currentUser);
        var delivery = await unitOfWork.Deliveries.GetByIdWithDetailsAsync(command.DeliveryId, ct)
            ?? throw DomainException.NotFound("delivery.not_found", $"Delivery '{command.DeliveryId}' was not found.");

        TenantGuard.EnsureSameCompany(currentUser, delivery.CompanyId);

        var reading = delivery.RecordXrfReading(
            command.AuPct,
            command.AgPct,
            command.CuPct,
            userId,
            command.AnomalyTolerancePct ?? Delivery.DefaultXrfAnomalyTolerancePct);

        await unitOfWork.Deliveries.AddXrfReadingAsync(reading, ct);
        await unitOfWork.SaveChangesAsync(ct);

        return delivery.ToDetailResult();
    }
}

public sealed record ApproveDeliveryCommand(
    Guid DeliveryId,
    decimal? FinalPurity = null) : ICommand<DeliveryDetailResult>;

public sealed class ApproveDeliveryValidator : AbstractValidator<ApproveDeliveryCommand>
{
    public ApproveDeliveryValidator()
    {
        RuleFor(x => x.DeliveryId).NotEmpty();
        RuleFor(x => x.FinalPurity)
            .GreaterThan(0m)
            .LessThanOrEqualTo(100m)
            .When(x => x.FinalPurity.HasValue);
    }
}

public sealed class ApproveDeliveryHandler(
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser) : ICommandHandler<ApproveDeliveryCommand, DeliveryDetailResult>
{
    public async ValueTask<DeliveryDetailResult> Handle(ApproveDeliveryCommand command, CancellationToken ct)
    {
        var userId = TenantGuard.RequireUserId(currentUser);
        var delivery = await unitOfWork.Deliveries.GetByIdWithDetailsAsync(command.DeliveryId, ct)
            ?? throw DomainException.NotFound("delivery.not_found", $"Delivery '{command.DeliveryId}' was not found.");

        TenantGuard.EnsureSameCompany(currentUser, delivery.CompanyId);

        delivery.Approve(userId, command.FinalPurity);
        await unitOfWork.SaveChangesAsync(ct);

        return delivery.ToDetailResult();
    }
}

public sealed record RejectDeliveryCommand(Guid DeliveryId) : ICommand<DeliveryDetailResult>;

public sealed class RejectDeliveryHandler(
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser) : ICommandHandler<RejectDeliveryCommand, DeliveryDetailResult>
{
    public async ValueTask<DeliveryDetailResult> Handle(RejectDeliveryCommand command, CancellationToken ct)
    {
        TenantGuard.RequireUserId(currentUser);
        var delivery = await unitOfWork.Deliveries.GetByIdWithDetailsAsync(command.DeliveryId, ct)
            ?? throw DomainException.NotFound("delivery.not_found", $"Delivery '{command.DeliveryId}' was not found.");

        TenantGuard.EnsureSameCompany(currentUser, delivery.CompanyId);

        delivery.Reject();
        await unitOfWork.SaveChangesAsync(ct);

        return delivery.ToDetailResult();
    }
}
