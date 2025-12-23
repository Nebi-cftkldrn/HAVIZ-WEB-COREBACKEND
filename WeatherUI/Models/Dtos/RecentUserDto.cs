namespace WeatherUI.Models.Dtos
{
    // Core API'nin döndüğü "son kayıt kullanıcı" modelini karşılar
    public sealed class RecentUserDto
    {
        public ulong user_id { get; set; }
        public string? full_name { get; set; }
        public string? email { get; set; }

        // Kayıt tarihi (API nasıl dönüyorsa DateTime)
        public DateTime created_at { get; set; }
    }
}
