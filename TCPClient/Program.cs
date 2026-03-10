using System;
using System.IO;
using System.Net.Sockets;
using System.Text;

namespace TCPClient
{
    class Program
    {
        // ---- Must match server key ----
        private const string EncryptionKey = "MySecretKey12345";

        static void Main(string[] args)
        {
            // User configurable inputs
            Console.Write("Enter server IP (e.g. 127.0.0.1): ");
            string serverIP = Console.ReadLine();

            Console.Write("Enter server port (e.g. 5000): ");
            int port = int.Parse(Console.ReadLine());

            Console.Write("Enter message to send (e.g. SetA-Two): ");
            string message = Console.ReadLine();

            try
            {
                TcpClient client = new TcpClient(serverIP, port);
                NetworkStream stream = client.GetStream();

                // --- Encrypt and send message ---
                string encrypted = Encrypt(message);
                byte[] data = Encoding.UTF8.GetBytes(encrypted);
                stream.Write(data, 0, data.Length);
                Console.WriteLine($"[Client] Sent (encrypted): {encrypted}");

                // --- Receive responses ---
                Console.WriteLine("[Client] Waiting for server responses...\n");
                StreamReader reader = new StreamReader(stream, Encoding.UTF8);

                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    string decrypted = Decrypt(line);
                    Console.WriteLine($"[Client] Received: {decrypted}");
                }

                client.Close();
                Console.WriteLine("\n[Client] Connection closed.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Client] Error: {ex.Message}");
            }

            Console.WriteLine("Press any key to exit...");
            Console.ReadKey();
        }

        // -------- Simple XOR Encryption --------
        static string Encrypt(string text)
        {
            StringBuilder result = new StringBuilder();
            for (int i = 0; i < text.Length; i++)
            {
                result.Append((char)(text[i] ^ EncryptionKey[i % EncryptionKey.Length]));
            }
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(result.ToString()));
        }

        // -------- Simple XOR Decryption --------
        static string Decrypt(string encrypted)
        {
            string decoded = Encoding.UTF8.GetString(Convert.FromBase64String(encrypted));
            StringBuilder result = new StringBuilder();
            for (int i = 0; i < decoded.Length; i++)
            {
                result.Append((char)(decoded[i] ^ EncryptionKey[i % EncryptionKey.Length]));
            }
            return result.ToString();
        }
    }
}