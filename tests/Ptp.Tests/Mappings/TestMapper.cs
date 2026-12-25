using AutoMapper;
using Microsoft.Extensions.Logging.Abstractions;
using Ptp.Business.Mappings;

namespace Ptp.Tests.Mappings {
    internal static class TestMapper {
        public static IMapper Instance { get; } = new MapperConfiguration(
            config => config.AddProfile<PtpMappingProfile>(), NullLoggerFactory.Instance).CreateMapper();
    }
}
