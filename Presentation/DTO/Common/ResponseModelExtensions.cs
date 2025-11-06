using AutoMapper;

namespace Presentation.DTO.Common;

public static class ResponseModelExtensions
{
    public static ResponseViewModel ToResponseViewModel<ResponseViewModel>(this object entity, IMapper mapper) where ResponseViewModel : IResponseViewModel
    {
        if (entity == null) throw new ArgumentNullException(nameof(entity));
        return mapper.Map<ResponseViewModel>(entity);
    }

    public static IEnumerable<ResponseViewModel> ToResponseViewModelList<ResponseViewModel>(this IEnumerable<object> entities, IMapper mapper) where ResponseViewModel : IResponseViewModel
    {
        if (entities == null) throw new ArgumentNullException(nameof(entities));
        return mapper.Map<IEnumerable<ResponseViewModel>>(entities);
    }

    public static List<ResponseViewModel> ToResponseViewModelList<ResponseViewModel>(this List<object> entities, IMapper mapper) where ResponseViewModel : IResponseViewModel
    {
        if (entities == null) throw new ArgumentNullException(nameof(entities));
        return mapper.Map<List<ResponseViewModel>>(entities);
    }

    public static ResponseViewModel? ToResponseViewModelOrNull<ResponseViewModel>(this object? entity, IMapper mapper) where ResponseViewModel : class, IResponseViewModel
    {
        if (entity == null) return null;
        return mapper.Map<ResponseViewModel>(entity);
    }
}

public interface IResponseViewModel
{
}
