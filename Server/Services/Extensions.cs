namespace StudentsDistribution.Server.Services
{
    public static class Extensions
    {
        public static IServiceCollection AddServices(this IServiceCollection services)
        {
            services.AddScoped<DistributionService>();
            services.AddScoped<RoomService>();
            services.AddScoped<StudentService>();
            services.AddScoped<SubjectService>();
            services.AddScoped<FileService>();
            services.AddScoped<DashboardService>();
            return services;
        }
    }
}
