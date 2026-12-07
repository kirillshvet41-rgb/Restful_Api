using AutoMapper;
using Restful_API.DTOs;
using Restful_API.Models;

namespace Restful_API.Mappings
{
    public class SportArenaProfile : Profile
    {
        public SportArenaProfile()
        {
            CreateMap<CreateClientDto, AthleteClientDocument>();
            CreateMap<UpdateClientDto, AthleteClientDocument>()
                .ForAllMembers(opts => opts.Condition((_, _, srcMember) => srcMember != null));
            CreateMap<AthleteClientDocument, ClientResponseDto>();

            CreateMap<CreateCourtDto, SportCourtDocument>();
            CreateMap<UpdateCourtDto, SportCourtDocument>()
                .ForAllMembers(opts => opts.Condition((_, _, srcMember) => srcMember != null));
            CreateMap<SportCourtDocument, CourtResponseDto>();

            CreateMap<ReserveSlotRequestDto, CourtReservationDocument>();
            CreateMap<CourtReservationDocument, ReservationResponseDto>();
        }
    }
}