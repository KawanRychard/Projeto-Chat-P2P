using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace ChatP2P
{
    public partial class MainWindow : Window
    {
        private TcpListener tcpListener;
        private TcpClient tcpClient;
        private NetworkStream networkStream;
        private string userName = "Usuário";
        private int listeningPort = 5000;
        private CancellationTokenSource cancellationTokenSource;
        private bool isConnected = false;

        public MainWindow()
        {
            InitializeComponent();
        }

        private void ListenButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(YourNameTextBox.Text))
                {
                    MessageBox.Show("Por favor, digite seu nome.", "Aviso");
                    return;
                }

                userName = YourNameTextBox.Text;

                if (!int.TryParse(YourPortTextBox.Text, out listeningPort) || listeningPort < 1024 || listeningPort > 65535)
                {
                    MessageBox.Show("Porta inválida. Use uma porta entre 1024 e 65535.", "Erro");
                    return;
                }

                cancellationTokenSource = new CancellationTokenSource();
                tcpListener = new TcpListener(IPAddress.Any, listeningPort);
                tcpListener.Start();

                ListenButton.IsEnabled = false;
                YourNameTextBox.IsEnabled = false;
                YourPortTextBox.IsEnabled = false;

                UpdateStatus($"Aguardando conexão na porta {listeningPort}...");

                Task.Run(() => AcceptConnectionAsync(cancellationTokenSource.Token));
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro ao iniciar escuta: {ex.Message}", "Erro");
            }
        }

        private async Task AcceptConnectionAsync(CancellationToken cancellationToken)
        {
            try
            {
                while (!cancellationToken.IsCancellationRequested)
                {
                    if (tcpListener != null)
                    {
                        TcpClient client = await tcpListener.AcceptTcpClientAsync();
                        tcpClient = client;
                        networkStream = client.GetStream();
                        isConnected = true;

                        Dispatcher.Invoke(() =>
                        {
                            UpdateStatus($"Conectado! Comunicação com outro usuário estabelecida.");
                            ConnectButton.IsEnabled = false;
                        });

                        await ReceiveMessagesAsync(cancellationToken);
                    }
                }
            }
            catch (ObjectDisposedException)
            {
                // Listener foi fechado, isso é normal
            }
            catch (SocketException) when (cancellationToken.IsCancellationRequested)
            {
                // Parar o listener pode encerrar AcceptTcpClientAsync com SocketException.
            }
            catch (Exception ex)
            {
                Dispatcher.Invoke(() =>
                {
                    MessageBox.Show($"Erro ao aceitar conexão: {ex.Message}", "Erro");
                    UpdateStatus("Desconectado");
                });
            }
        }

        private void ConnectButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(YourNameTextBox.Text))
                {
                    MessageBox.Show("Por favor, digite seu nome.", "Aviso");
                    return;
                }

                userName = YourNameTextBox.Text;

                if (!int.TryParse(RemotePortTextBox.Text, out int remotePort) || remotePort < 1024 || remotePort > 65535)
                {
                    MessageBox.Show("Porta inválida.", "Erro");
                    return;
                }

                string remoteIP = RemoteIPTextBox.Text;
                cancellationTokenSource = new CancellationTokenSource();
                tcpClient = new TcpClient();

                ConnectButton.IsEnabled = false;
                ListenButton.IsEnabled = false;

                Task.Run(() => ConnectToRemoteAsync(remoteIP, remotePort, cancellationTokenSource.Token));
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro: {ex.Message}", "Erro");
            }
        }

        private async Task ConnectToRemoteAsync(string remoteIP, int remotePort, CancellationToken cancellationToken)
        {
            try
            {
                await tcpClient.ConnectAsync(remoteIP, remotePort);
                networkStream = tcpClient.GetStream();
                isConnected = true;

                Dispatcher.Invoke(() =>
                {
                    UpdateStatus($"Conectado a {remoteIP}:{remotePort}");
                    RemoteIPTextBox.IsEnabled = false;
                    RemotePortTextBox.IsEnabled = false;
                });

                await ReceiveMessagesAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                Dispatcher.Invoke(() =>
                {
                    MessageBox.Show($"Erro ao conectar: {ex.Message}", "Erro");
                    UpdateStatus("Desconectado");
                    ConnectButton.IsEnabled = true;
                    ListenButton.IsEnabled = true;
                });
            }
        }

        private async Task ReceiveMessagesAsync(CancellationToken cancellationToken)
        {
            byte[] buffer = new byte[4096];
            List<byte> pendingBytes = new List<byte>();
            try
            {
                while (!cancellationToken.IsCancellationRequested && isConnected)
                {
                    int bytesRead = await networkStream.ReadAsync(buffer, 0, buffer.Length, cancellationToken);

                    if (bytesRead == 0)
                    {
                        // Conexão fechada
                        break;
                    }

                    for (int i = 0; i < bytesRead; i++)
                    {
                        if (buffer[i] == (byte)'\n')
                        {
                            string message = Encoding.UTF8.GetString(pendingBytes.ToArray());
                            pendingBytes.Clear();
                            Dispatcher.Invoke(() => DisplayMessage(message, false));
                            continue;
                        }

                        pendingBytes.Add(buffer[i]);
                        if (pendingBytes.Count > 16384)
                        {
                            throw new InvalidOperationException("A mensagem recebida excede o limite permitido.");
                        }
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // Cancelamento normal
            }
            catch (Exception ex)
            {
                Dispatcher.Invoke(() =>
                {
                    MessageBox.Show($"Erro ao receber mensagem: {ex.Message}", "Erro");
                });
            }
            finally
            {
                Dispatcher.Invoke(() =>
                {
                    Disconnect();
                });
            }
        }

        private void SendButton_Click(object sender, RoutedEventArgs e)
        {
            SendMessage();
        }

        private void MessageInput_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == System.Windows.Input.Key.Return)
            {
                SendMessage();
                e.Handled = true;
            }
        }

        private void SendMessage()
        {
            try
            {
                if (!isConnected)
                {
                    MessageBox.Show("Você não está conectado a ninguém.", "Aviso");
                    return;
                }

                if (string.IsNullOrWhiteSpace(MessageInput.Text))
                {
                    return;
                }

                string text = MessageInput.Text.Replace("\r", " ").Replace("\n", " ");
                string message = $"{userName}: {text}";
                byte[] data = Encoding.UTF8.GetBytes(message + "\n");
                networkStream.Write(data, 0, data.Length);
                networkStream.Flush();

                DisplayMessage(message, true);
                MessageInput.Clear();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro ao enviar mensagem: {ex.Message}", "Erro");
                Disconnect();
            }
        }

        private void DisplayMessage(string message, bool isOwn)
        {
            string displayText = $"{(isOwn ? "[Você] " : "[Remoto] ")}{message}\n";
            ChatDisplay.Text += displayText;

            // Scroll automático para o final
            if (ChatDisplay.Parent is ScrollViewer scrollViewer)
            {
                scrollViewer.ScrollToEnd();
            }
        }

        private void UpdateStatus(string status)
        {
            StatusText.Text = status;
        }

        private void DisconnectButton_Click(object sender, RoutedEventArgs e)
        {
            Disconnect();
        }

        private void Disconnect()
        {
            isConnected = false;
            cancellationTokenSource?.Cancel();
            networkStream?.Close();
            tcpClient?.Close();
            tcpListener?.Stop();

            UpdateStatus("Desconectado");
            ListenButton.IsEnabled = true;
            ConnectButton.IsEnabled = true;
            YourNameTextBox.IsEnabled = true;
            YourPortTextBox.IsEnabled = true;
            RemoteIPTextBox.IsEnabled = true;
            RemotePortTextBox.IsEnabled = true;

            MessageInput.Clear();
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            Disconnect();
        }
    }
}
