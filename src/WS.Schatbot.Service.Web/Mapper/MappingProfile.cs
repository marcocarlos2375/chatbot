using AutoMapper;
using WS.Schatbot.Interface.DTO.Chat;
using WS.Schatbot.Interface.DTO.KnowledgeBase;
using WS.Schatbot.Interface.DTO.SystemPrompt;
using WS.Schatbot.Interface.DTO.Ticket;
using WS.Schatbot.Interface.DTO.Rag;
using WS.Schatbot.Interface.DTO.User;
using WS.Schatbot.Service.Web.Model.Chat;
using WS.Schatbot.Service.Web.Model.KnowledgeBase;
using WS.Schatbot.Service.Web.Model.Ticket;
using WS.Schatbot.Service.Web.Model.Rag;
using WS.Schatbot.Service.Web.Model.User;

namespace WS.Schatbot.Service.Web.Mapper;

public class MappingProfile : Profile
{
    public MappingProfile()
    {
        CreateMap<ChatSession, ChatSessionDto>().ReverseMap();
        CreateMap<ChatSession, ChatSessionSummaryDto>();
        CreateMap<ChatMessage, ChatMessageDto>().ReverseMap();
        CreateMap<Ticket, TicketDto>().ReverseMap();
        CreateMap<KnowledgeArticle, KnowledgeArticleDto>().ReverseMap();
        CreateMap<AppUser, UserInfoDto>().ReverseMap();
        CreateMap<UserRole, UserRoleDto>();
        CreateMap<SystemPrompt, SystemPromptDto>();
        CreateMap<RagDocument, RagDocumentDto>()
            .ForMember(d => d.HasFile, opt => opt.MapFrom(s => s.StoragePath != null));
    }
}
