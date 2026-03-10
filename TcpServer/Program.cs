using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Text.Json;

namespace TCPServer
{
    class Program
    {
        // ---- Encryption Key (must match client) ----
        private const string EncryptionKey = "MySecretKey12345";

        // ---- The Data Collection ----
        private static Dictionary<string, Dictionary<string, int>> dataCollection =
            new Dictionary<string, Dictionary<string, int>>()
            {
                { "SetA", new Dictionary<string, int> { { "One", 1 }, { "Two", 2 } } },
                { "SetB", new Dictionary<string, int> { { "Three", 3 }, { "Four", 4 } } },
                { "SetC", new Dictionary<string, int> { { "Five", 5 }, { "Six", 6 } } },
                { "SetD", new Dictionary<string, int> { { "Seven", 7 }, { "Eight", 8 } } },
                { "SetE", new Dictionary<string, int> { { "Nine", 9 }, { "Ten", 10 } } }
            };

        static void Main(string[] args)
        {
            Console.Write("Enter server port to listen on (e.g. 5000): ");
            int port = int.Parse(Console.ReadLine());

            TcpListener listener = new TcpListener(IPAddress.Any, port);
            listener.Start();
            Console.WriteLine($"[Server] Listening on port {port}...");

            // Accept multiple clients using threads
            while (true)
            {
                TcpClient client = listener.AcceptTcpClient();
                Console.WriteLine("[Server] Client connected!");
                Thread t = new Thread(() => HandleClient(client));
                t.Start();
            }
        }

        static void HandleClient(TcpClient client)
        {
            NetworkStream stream = client.GetStream();

            try
            {
                // --- Receive encrypted message from client ---
                byte[] buffer = new byte[1024];
                int bytesRead = stream.Read(buffer, 0, buffer.Length);
                string encryptedMsg = Encoding.UTF8.GetString(buffer, 0, bytesRead);

                // --- Decrypt the message ---
                string receivedString = Decrypt(encryptedMsg);
                Console.WriteLine($"[Server] Received (decrypted): {receivedString}");

                // --- Parse the string e.g. "SetA-Two" ---
                string[] parts = receivedString.Split('-');
                if (parts.Length != 2)
                {
                    SendEncrypted(stream, "EMPTY");
                    return;
                }

                string setKey = parts[0];   // e.g. "SetA"
                string itemKey = parts[1];  // e.g. "Two"

                // --- Look up in collection ---
                if (dataCollection.ContainsKey(setKey) &&
                    dataCollection[setKey].ContainsKey(itemKey))
                {
                    int n = dataCollection[setKey][itemKey];
                    Console.WriteLine($"[Server] Found value: {n}. Sending time {n} times.");

                    for (int i = 0; i < n; i++)
                    {
                        string timeMsg = DateTime.Now.ToString("dd-MM-yyyy HH:mm:ss");
                        SendEncrypted(stream, timeMsg);
                        Console.WriteLine($"[Server] Sent: {timeMsg}");
                        Thread.Sleep(1000); // 1 second interval
                    }
                }
                else
                {
                    Console.WriteLine("[Server] Key not found. Sending EMPTY.");
                    SendEncrypted(stream, "EMPTY");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Server] Error: {ex.Message}");
            }
            finally
            {
                client.Close();
                Console.WriteLine("[Server] Client disconnected.");
            }
        }

        // -------- Send encrypted message over stream --------
        static void SendEncrypted(NetworkStream stream, string message)
        {
            string encrypted = Encrypt(message);
            byte[] data = Encoding.UTF8.GetBytes(encrypted + "\n"); // \n as delimiter
            stream.Write(data, 0, data.Length);
            stream.Flush();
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