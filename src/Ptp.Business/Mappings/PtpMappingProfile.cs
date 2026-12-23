using AutoMapper;
using Ptp.Business.Dtos;
using Ptp.Data.Entities;

namespace Ptp.Business.Mappings {
    public class PtpMappingProfile : Profile {
        public PtpMappingProfile() {
            CreateMap<Country, CountryDto>();
            CreateMap<Place, PlaceDto>();
            CreateMap<Currency, CurrencyDto>();
            CreateMap<Journey, JourneyListItemDto>();
            CreateMap<Journey, JourneyDetailsDto>()
                .ForMember(dto => dto.PlaceIds, options => options.MapFrom(
                    journey => journey.JourneyPlaces.Select(link => link.PlaceId).ToArray()));
        }
    }
}
