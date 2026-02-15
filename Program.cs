using System.Net;
using System.Net.Sockets;
using System.Text;

namespace MessengerServer;

class Program
{
    private static List<TcpClient> _clients = new();
    private static readonly object _lock = new();

    static async Task Main(string[] args)
    {
        Console.Title = "Messenger Server";
        int port = 8888;
        TcpListener listener = new TcpListener(IPAddress.Any, port);
        listener.Start();
        Console.WriteLine($"[SERVER] Запущен на порту {port}. Ожидание клиентов...");

        while (true)
        {
            TcpClient client = await listener.AcceptTcpClientAsync();
            lock (_lock)
            {
                _clients.Add(client);
                Console.WriteLine($"[SERVER] Клиент подключён. Всего: {_clients.Count}");
                Console.WriteLine($"[SERVER] Активные клиенты: {string.Join(", ", _clients.Select((c, i) => $"Клиент{i + 1}"))}");
            }

            _ = Task.Run(() => HandleClient(client));
        }
    }

    private static async Task HandleClient(TcpClient client)
    {
        NetworkStream stream = client.GetStream();
        byte[] buffer = new byte[1024];
        string clientId = Guid.NewGuid().ToString().Substring(0, 8);

        try
        {
            while (true)
            {
                int bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length);
                if (bytesRead == 0)
                {
                    Console.WriteLine($"[SERVER] Клиент {clientId} отключился (0 байт)");
                    break;
                }

                string message = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                Console.WriteLine($"[SERVER] Получено от {clientId}: {message}");

                lock (_lock)
                {
                    Console.WriteLine($"[SERVER] Рассылаю сообщение {_clients.Count} клиентам");

                    var clientsCopy = _clients.ToList();

                    foreach (var c in clientsCopy)
                    {
                        try
                        {
                            if (c.Connected)
                            {
                                NetworkStream ns = c.GetStream();
                                ns.Write(buffer, 0, bytesRead);
                                ns.Flush();
                                Console.WriteLine($"[SERVER] Сообщение отправлено клиенту");
                            }
                            else
                            {
                                Console.WriteLine($"[SERVER] Клиент не подключён, удаляю");
                                _clients.Remove(c);
                            }
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"[SERVER] Ошибка отправки клиенту: {ex.Message}");
                            _clients.Remove(c);
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[SERVER] Ошибка с клиентом {clientId}: {ex.Message}");
        }
        finally
        {
            lock (_lock)
            {
                _clients.Remove(client);
                Console.WriteLine($"[SERVER] Клиент {clientId} отключён. Осталось: {_clients.Count}");
            }
            client.Close();
        }
    }
}