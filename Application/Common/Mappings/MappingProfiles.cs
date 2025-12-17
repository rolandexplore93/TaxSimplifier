//using AutoMapper;
//using System.Reflection;

//namespace Application.Common.Mappings;
//public class MappingProfiles : Profile
//{
//    public MappingProfiles(Assembly[] assemblies)
//    {
//        AddProfiles(assemblies);
//    }

//    private void AddProfiles(Assembly[] assemblies)
//    {
//        foreach (Assembly assembly in assemblies)
//        {
//            AddAssemblyProfiles(assembly);
//        }
//    }

//    private void AddAssemblyProfiles(Assembly assembly)
//    {
//        var mapFromTypes = assembly.GetExportedTypes() // all .cs and interfaces within an assembly
//            .Where(t => t.GetInterfaces().Any(i =>  // .cs implementing an interface in the assembly
//                i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IMapFrom<>)))
//            .ToList();

//        foreach (var mapFromType in mapFromTypes)
//        {
//            var instance = Activator.CreateInstance(mapFromType);
//            var mappingMethod = mapFromType.GetMethod("Map") ?? mapFromType.GetInterface("IMapFrom`1")!.GetMethod("Map");
//            mappingMethod?.Invoke(instance, new object[] { this });
//        }

//        assembly.GetExportedTypes().ToList().ForEach(type => CreateMap(type, type));
//    }
//}
