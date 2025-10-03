using AutoMapper;
using IrMailSystem.Shared.Mappers;
using Microsoft.Extensions.DependencyInjection;

namespace IrMailSystem.Shared.Extensions
{
    public static class AutoMapperExtensions
    {
        /// <summary>
        /// Đăng ký AutoMapper với tất cả profiles
        /// </summary>
        /// <param name="services"></param>
        /// <returns></returns>
        public static IServiceCollection AddAutoMapperProfiles(this IServiceCollection services)
        {
            // Sử dụng AddAutoMapper từ AutoMapper.Extensions.Microsoft.DependencyInjection
            services.AddAutoMapper(typeof(UserProfile));

            return services;
        }

        /// <summary>
        /// Extension method để mapping entity sang model
        /// </summary>
        /// <typeparam name="TDestination"></typeparam>
        /// <param name="source"></param>
        /// <param name="mapper"></param>
        /// <returns></returns>
        public static TDestination MapTo<TDestination>(this object source, IMapper mapper)
        {
            return mapper.Map<TDestination>(source);
        }

        /// <summary>
        /// Extension method để mapping entity sang model với destination object có sẵn
        /// </summary>
        /// <typeparam name="TSource"></typeparam>
        /// <typeparam name="TDestination"></typeparam>
        /// <param name="source"></param>
        /// <param name="destination"></param>
        /// <param name="mapper"></param>
        /// <returns></returns>
        public static TDestination MapTo<TSource, TDestination>(this TSource source, TDestination destination, IMapper mapper)
        {
            return mapper.Map(source, destination);
        }

        /// <summary>
        /// Extension method để mapping list entities sang list models
        /// </summary>
        /// <typeparam name="TDestination"></typeparam>
        /// <param name="source"></param>
        /// <param name="mapper"></param>
        /// <returns></returns>
        public static List<TDestination> MapToList<TDestination>(this System.Collections.IEnumerable source, IMapper mapper)
        {
            return mapper.Map<List<TDestination>>(source);
        }

        /// <summary>
        /// Extension method để mapping IQueryable entities sang IQueryable models
        /// </summary>
        /// <typeparam name="TDestination"></typeparam>
        /// <param name="source"></param>
        /// <param name="mapper"></param>
        /// <returns></returns>
        public static IQueryable<TDestination> ProjectTo<TDestination>(this IQueryable source, IMapper mapper)
        {
            return mapper.ProjectTo<TDestination>(source);
        }
    }
}