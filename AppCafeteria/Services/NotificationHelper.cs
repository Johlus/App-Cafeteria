using Plugin.LocalNotification;
using System.Reflection;

namespace AppCafeteria.Services;

public static class NotificationHelper
{
    public static async Task SendNotificationAsync(string title, string message)
    {
        try
        {
            // 1. Verificar permisos
            if (await LocalNotificationCenter.Current.AreNotificationsEnabled() == false)
            {
                await LocalNotificationCenter.Current.RequestNotificationPermission();
            }

            // 2. BÚSQUEDA AGRESIVA DE TIPOS
            Type? notificationType = null;
            Type? scheduleType = null;

            var assemblies = AppDomain.CurrentDomain.GetAssemblies();
            foreach (var assembly in assemblies)
            {
                if (assembly.FullName?.Contains("LocalNotification") == true)
                {
                    try 
                    {
                        var types = assembly.GetTypes();
                        // Buscamos las clases por nombre simple, ignorando el namespace exacto
                        notificationType ??= types.FirstOrDefault(t => t.Name == "NotificationRequest");
                        scheduleType ??= types.FirstOrDefault(t => t.Name == "NotificationRequestSchedule");
                    }
                    catch { continue; }
                }
            }

            if (notificationType != null && scheduleType != null)
            {
                // 3. Crear instancias
                dynamic request = Activator.CreateInstance(notificationType)!;
                request.NotificationId = new Random().Next(1000, 9999);
                request.Title = title;
                request.Description = message;
                request.BadgeNumber = 1;

                dynamic schedule = Activator.CreateInstance(scheduleType)!;
                schedule.NotifyTime = DateTime.Now.AddSeconds(1);
                request.Schedule = schedule;

                // 4. Disparar
                await LocalNotificationCenter.Current.Show(request);
                System.Diagnostics.Debug.WriteLine($"[NOTIFICATION SUCCESS] ¡Banner disparado! -> {title}");
            }
            else
            {
                System.Diagnostics.Debug.WriteLine("[NOTIFICATION ERROR] No se encontraron las clases incluso con búsqueda agresiva.");
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[NOTIFICATION FATAL ERROR] {ex.Message}");
        }
    }
}
