using eCommerce.API.Sagas;
using eCommerce.API.Sagas.Steps;

namespace eCommerce.API
{
    public static class ServiceRegistration
    {

        public static IServiceCollection AddPresentationDependencies(
            this IServiceCollection services)
        {
            // The orchestrator runs the steps in the order they are registered here.
            services.AddScoped<ISagaStep, CreateOrderStep>();
            services.AddScoped<ISagaStep, ReserveStockStep>();
            services.AddScoped<ISagaStep, ProcessPaymentStep>();
            services.AddScoped<ISagaStep, ConfirmOrderStep>();
            services.AddScoped<OrderSagaOrchestrator>();
            services.AddScoped<OrderSagaStore>();

            return services;
        }

    }
}