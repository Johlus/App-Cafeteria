using Supabase;

namespace AppCafeteria.Services;

public class SupabaseService
{
    private static Supabase.Client _client;
    
    private const string SupabaseUrl = "https://pnakdfahansextifqord.supabase.co";
    private const string SupabaseKey = "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJpc3MiOiJzdXBhYmFzZSIsInJlZiI6InBuYWtkZmFoYW5zZXh0aWZxb3JkIiwicm9sZSI6ImFub24iLCJpYXQiOjE3NzQ3MzcwNTMsImV4cCI6MjA5MDMxMzA1M30.KNy_sL4oUbEnGoZGquvIACWMsXc6mqbDgh1qxF35dMI";

    public static Supabase.Client Client
    {
        get
        {
            if (_client == null)
            {
                var options = new SupabaseOptions
                {
                    // Desactivar Realtime temporalmente para evitar crash de Websocket
                    AutoConnectRealtime = false
                };
                _client = new Supabase.Client(SupabaseUrl, SupabaseKey, options);
            }
            return _client;
        }
    }

    public static async Task InitializeAsync()
    {
        await Client.InitializeAsync();
    }
}
