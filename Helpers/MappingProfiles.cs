using AutoMapper;
using GYM.DAL.Models;
using GYM.ViewModels;

namespace GYM.Helpers
{
    public class MappingProfiles : Profile
    {
        public MappingProfiles()
        {
            // Plan
            CreateMap<Plan, PlanViewModel>()
                .ForMember(dest => dest.PlanName, opt => opt.MapFrom(src => src.Name))
                .ReverseMap()
                .ForMember(dest => dest.Name, opt => opt.MapFrom(src => src.PlanName));

            // Trainer
            CreateMap<Trainer, TrainerViewModel>()
                .ForMember(dest => dest.BuildingNumber, opt => opt.MapFrom(src => src.Address.BuildingNumber))
                .ForMember(dest => dest.Street, opt => opt.MapFrom(src => src.Address.Street))
                .ForMember(dest => dest.City, opt => opt.MapFrom(src => src.Address.City))
                .ReverseMap()
                .AfterMap((src, dest) =>
                {
                    dest.Address = new Address
                    {
                        BuildingNumber = src.BuildingNumber,
                        Street = src.Street,
                        City = src.City
                    };
                });

            // Member
            CreateMap<Member, MemberViewModel>()
                .ForMember(dest => dest.BuildingNumber, opt => opt.MapFrom(src => src.Address.BuildingNumber))
                .ForMember(dest => dest.Street, opt => opt.MapFrom(src => src.Address.Street))
                .ForMember(dest => dest.City, opt => opt.MapFrom(src => src.Address.City))
                .ForMember(dest => dest.Height, opt => opt.MapFrom(src => src.HealthRecord.Height))
                .ForMember(dest => dest.Weight, opt => opt.MapFrom(src => src.HealthRecord.Weight))
                .ForMember(dest => dest.BloodType, opt => opt.MapFrom(src => src.HealthRecord.BloodType))
                .ForMember(dest => dest.Note, opt => opt.MapFrom(src => src.HealthRecord.Note))
                .ForMember(dest => dest.ActivePlanName, opt => opt.MapFrom(src => src.Memberships.OrderByDescending(m => m.CreatedAt).FirstOrDefault(m => m.EndDate > DateTime.Now) != null ? src.Memberships.OrderByDescending(m => m.CreatedAt).First(m => m.EndDate > DateTime.Now).Plan!.Name : "No Active Plan"))
                .ReverseMap()
                .AfterMap((src, dest) =>
                {
                    dest.Address = new Address
                    {
                        BuildingNumber = src.BuildingNumber,
                        Street = src.Street,
                        City = src.City
                    };
                    dest.HealthRecord = new HealthRecord
                    {
                        Height = src.Height,
                        Weight = src.Weight,
                        BloodType = src.BloodType,
                        Note = src.Note
                    };
                });

            // Session
            CreateMap<Session, SessionViewModel>()
                .ForMember(dest => dest.CategoryName, opt => opt.MapFrom(src => src.Category != null ? src.Category.CategoryName : null))
                .ForMember(dest => dest.TrainerName, opt => opt.MapFrom(src => src.Trainer != null ? src.Trainer.Name : null))
                .ForMember(dest => dest.BookedSlots, opt => opt.MapFrom(src => src.Bookings != null ? src.Bookings.Count : 0));

            CreateMap<Session, UpdateSessionViewModel>()
                .ForMember(dest => dest.CategoryName, opt => opt.MapFrom(src => src.Category != null ? src.Category.CategoryName : null))
                .ForMember(dest => dest.TrainerName, opt => opt.MapFrom(src => src.Trainer != null ? src.Trainer.Name : null));

            // Booking & MemberSession
            CreateMap<Booking, BookingMemberItemViewModel>()
                .ForMember(dest => dest.MemberName, opt => opt.MapFrom(src => src.Member != null ? src.Member.Name : string.Empty))
                .ForMember(dest => dest.MemberPhone, opt => opt.MapFrom(src => src.Member != null ? src.Member.Phone : string.Empty));

            CreateMap<Session, MemberSessionViewModel>()
                .ForMember(dest => dest.SessionId, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.CategoryName, opt => opt.MapFrom(src => src.Category != null ? src.Category.CategoryName : null))
                .ForMember(dest => dest.TrainerName, opt => opt.MapFrom(src => src.Trainer != null ? src.Trainer.Name : null))
                .ForMember(dest => dest.BookedSlots, opt => opt.MapFrom(src => src.Bookings != null ? src.Bookings.Count : 0))
                .ForMember(dest => dest.Members, opt => opt.MapFrom(src => src.Bookings != null ? src.Bookings : new List<Booking>()));

            // Membership
            CreateMap<Membership, MembershipViewModel>()
                .ForMember(dest => dest.MemberName, opt => opt.MapFrom(src => src.Member != null ? src.Member.Name : null))
                .ForMember(dest => dest.PlanName, opt => opt.MapFrom(src => src.Plan != null ? src.Plan.Name : null));
        }
    }
}
