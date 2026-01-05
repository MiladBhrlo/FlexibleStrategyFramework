# Flexible Strategy Framework

A generic, domain-independent strategy pattern framework for .NET with pipeline support, dynamic scripting, and monitoring capabilities.

## Features

- **Domain Independent**: Works with any domain or context type
- **Flexible Pipeline**: Sequential and parallel execution modes
- **Dynamic Scripting**: JavaScript and Lua script support
- **Comprehensive Monitoring**: Built-in metrics collection
- **Source Generators**: Automatic strategy registration
- **Enterprise Ready**: Circuit breaker, retry policies, distributed tracing

## Quick Start

1. Install the package:

```bash
dotnet add package FlexibleStrategyFramework
```

2. Configure services:

```csharp
services.AddFlexibleStrategyFramework(options =>
{
    options.EnableMetrics = true;
    options.DefaultTimeout = TimeSpan.FromMinutes(1);
});
```

3. Configure services:

```csharp
public class OrderContext : BaseContext
{
    public string OrderId { get; set; }
    public decimal TotalAmount { get; set; }
}
```

4. Configure services:

```csharp
[StrategyStep(typeof(OrderContext), Priority = 100)]
public class DiscountStrategy : IStrategyStep<OrderContext>
{
    public async Task<StepResult> ExecuteAsync(OrderContext context)
    {
        // Your logic here
        return StepResult.Success();
    }
}
```

5. Configure services:

```csharp
var result = await _pipeline.ExecuteAsync(context);
```

## Packages

Package Description NuGet
FlexibleStrategyFramework Main package with core features https://img.shields.io/nuget/v/FlexibleStrategyFramework
FlexibleStrategyFramework.Abstractions Interface-only package https://img.shields.io/nuget/v/FlexibleStrategyFramework.Abstractions
FlexibleStrategyFramework.Extensions.DynamicScripting JavaScript and Lua support https://img.shields.io/nuget/v/FlexibleStrategyFramework.Extensions.DynamicScripting
FlexibleStrategyFramework.Extensions.Monitoring Metrics and monitoring https://img.shields.io/nuget/v/FlexibleStrategyFramework.Extensions.Monitoring

## Documentation

- **Getting Started**

- **Advanced Usage**

- **API Reference**

- **Samples**

## Contributing

Please read CONTRIBUTING.md for details on our code of conduct and the process for submitting pull requests.

## License

This project is licensed under the MIT License - see the LICENSE file for details.
