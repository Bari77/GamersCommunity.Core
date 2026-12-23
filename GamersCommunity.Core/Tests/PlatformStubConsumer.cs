using GamersCommunity.Core.Rabbit;
using Microsoft.Extensions.Options;
using Serilog.Core;

namespace GamersCommunity.Core.Tests;

internal sealed class PlatformStubConsumer(IOptions<RabbitMQSettings> options, BusRouter router)
    : BasicServiceConsumer(options, router, Logger.None);
