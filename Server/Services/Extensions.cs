namespace StudentsDistribution.Server.Services
{
    public static class Extensions
    {
        public static IServiceCollection AddServices(this IServiceCollection services)
        {
            services.AddScoped<RoomService>();
            services.AddScoped<StudentService>();
            services.AddScoped<SubjectService>();
            return services;
        }
    }
}
