using Microsoft.Azure.NotificationHubs;
using System.Diagnostics;

namespace AppCafeteria.Services;

public static class AzureService
{
    private const string HubName = "MorningRitual-hub";
    private const string FullSas = "Endpoint=sb://MorningRitual-ns.servicebus.windows.net/;SharedAccessKeyName=DefaultFullSharedAccessSignature;SharedAccessKey=2tU0FUiKr1Mx50PCEEVBiL9i/K8uf02J4FAgr33gNs0=";

    private static NotificationHubClient _hubClient = NotificationHubClient.CreateClientFromConnectionString(FullSas, HubName);

    public static async Task NotificarCambioEstadoAzure(string pedidoId, string nuevoEstado)
    {
        try
        {
            // --- FORMATO FCM v1 (El estándar que configuraste en Azure) ---
            // FCM v1 requiere que el mensaje vaya envuelto en un objeto "message"
            var alertV1 = $@"
            {{
                ""message"": {{
                    ""notification"": {{
                        ""title"": ""The Morning Ritual"",
                        ""body"": ""Tu pedido #{pedidoId.Substring(0,5)} ahora está: {nuevoEstado}""
                    }},
                    ""data"": {{
                        ""pedidoId"": ""{pedidoId}"",
                        ""nuevoEstado"": ""{nuevoEstado}""
                    }}
                }}
            }}";

            // Usamos el método específico para FCM v1
            await _hubClient.SendFcmV1NativeNotificationAsync(alertV1);

            Debug.WriteLine($"[AZURE HUB v1] Notificación enviada exitosamente al Hub para el pedido {pedidoId}");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[AZURE ERROR v1] Falló el envío a través de FCM v1: {ex.Message}");
        }
    }

    public static async Task NotificarNuevoPedidoAzure(string clienteNombre, decimal total)
    {
        try
        {
            var alertV1 = $@"
            {{
                ""message"": {{
                    ""notification"": {{
                        ""title"": ""¡Nuevo Pedido Recibido!"",
                        ""body"": ""{clienteNombre} acaba de ordenar. Total: ${total:F2}""
                    }},
                    ""data"": {{
                        ""tipo"": ""nuevo_pedido"",
                        ""cliente"": ""{clienteNombre}""
                    }}
                }}
            }}";

            await _hubClient.SendFcmV1NativeNotificationAsync(alertV1, "admin");
            Debug.WriteLine($"[AZURE HUB] Notificación de NUEVO PEDIDO enviada para {clienteNombre}");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[AZURE ERROR] Falló el envío de nuevo pedido: {ex.Message}");
        }
    }

    public static async Task NotificarCancelacionAzure(string clienteNombre, string pedidoId)
    {
        try
        {
            string idCorto = pedidoId.Length > 5 ? pedidoId.Substring(0, 5) : pedidoId;
            var alertV1 = $@"
            {{
                ""message"": {{
                    ""notification"": {{
                        ""title"": ""¡Pedido Cancelado!"",
                        ""body"": ""{clienteNombre} ha cancelado la orden #{idCorto}.""
                    }},
                    ""data"": {{
                        ""tipo"": ""cancelacion"",
                        ""pedidoId"": ""{pedidoId}""
                    }}
                }}
            }}";

            await _hubClient.SendFcmV1NativeNotificationAsync(alertV1, "admin");
            Debug.WriteLine($"[AZURE HUB] Notificación de CANCELACIÓN enviada para pedido {idCorto}");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[AZURE ERROR] Falló el envío de cancelación: {ex.Message}");
        }
    }
}
