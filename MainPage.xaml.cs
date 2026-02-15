using System;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace CorporateMessenger;

public partial class MainPage : ContentPage
{
    private TcpClient client;
    private NetworkStream stream;
    private Thread receiveThread;
    private bool isConnected = false;

    public MainPage()
    {
        InitializeComponent();
        ConnectToServer();
    }

    private async void ConnectToServer()
    {
        try
        {
            Dispatcher.Dispatch(() => MessagesCollectionView.ItemsSource = null);

            client = new TcpClient();
            await client.ConnectAsync("10.0.2.2", 8888);
            stream = client.GetStream();
            isConnected = true;

            Dispatcher.Dispatch(() => StatusLabel.Text = "Подключено");
            receiveThread = new Thread(ReceiveMessages);
            receiveThread.Start();
        }
        catch (Exception ex)
        {
            Dispatcher.Dispatch(() => StatusLabel.Text = $"Ошибка: {ex.Message}");
        }
    }

    private void ReceiveMessages()
    {
        byte[] buffer = new byte[4096];

        while (isConnected && client.Connected)
        {
            try
            {
                int bytesRead = stream.Read(buffer, 0, buffer.Length);
                if (bytesRead > 0)
                {
                    string message = Encoding.UTF8.GetString(buffer, 0, bytesRead);

                    Dispatcher.Dispatch(() => {
                        var messages = new List<string>();
                        if (MessagesCollectionView.ItemsSource is List<string> oldList){messages.AddRange(oldList);}
                        messages.Add(message);
                        MessagesCollectionView.ItemsSource = null;
                        MessagesCollectionView.ItemsSource = messages;
                    });
                }
            }
            catch
            {
                break;
            }
        }
    }

    private async void SendButton_Clicked(object sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(MessageEntry.Text))
            return;

        if (!isConnected || client == null || !client.Connected)
        {
            await DisplayAlert("Ошибка", "Нет подключения к серверу", "OK");
            return;
        }

        try
        {
            string text = MessageEntry.Text;
            byte[] data = Encoding.UTF8.GetBytes(text);
            await stream.WriteAsync(data, 0, data.Length);
            await stream.FlushAsync();

            MessageEntry.Text = "";
        }
        catch (Exception ex)
        {
            await DisplayAlert("Ошибка отправки", ex.Message, "OK");
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        isConnected = false;
        receiveThread?.Join(1000);
        stream?.Close();
        client?.Close();
    }
}