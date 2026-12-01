using ErpMinero.Api.Contracts.Operations;
using ErpMinero.Application.Operations.Closures;
using ErpMinero.Application.Operations.Deliveries;
using ErpMinero.Application.Pricing;
using ErpMinero.Application.Suppliers;
using Mapster;

namespace ErpMinero.Api.Mapping;

public sealed class OperationsMappingConfig : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        // Requests -> Commands
        config.NewConfig<SupplierPhoneRequest, SupplierPhoneInput>();
        config.NewConfig<CreateSupplierRequest, CreateSupplierCommand>();
        config.NewConfig<RegisterGoldPriceRequest, RegisterGoldPriceCommand>();
        config.NewConfig<CreateDeliveryRequest, CreateDeliveryCommand>();
        config.NewConfig<CreatePurchaseClosureRequest, CreatePurchaseClosureCommand>();

        // Results -> Responses
        config.NewConfig<SupplierPhoneResult, SupplierPhoneResponse>();
        config.NewConfig<SupplierDetailResult, SupplierDetailResponse>();
        config.NewConfig<GoldPriceResult, GoldPriceResponse>();
        config.NewConfig<XrfReadingResult, XrfReadingResponse>();
        config.NewConfig<DeliveryDetailResult, DeliveryDetailResponse>();
        config.NewConfig<PurchaseClosureDetailResult, PurchaseClosureDetailResponse>();
    }
}
