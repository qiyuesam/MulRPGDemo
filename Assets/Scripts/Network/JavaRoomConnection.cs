using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

// Owns one TCP connection. Only the Unity thread consumes Incoming.
internal sealed class JavaRoomConnection : IDisposable
{
    private const int QueueLimit = 128;
    private readonly TcpClient socket = new TcpClient();
    private readonly ConcurrentQueue<string> outgoing = new ConcurrentQueue<string>();
    private readonly SemaphoreSlim sendReady = new SemaphoreSlim(0);
    private readonly CancellationTokenSource stopping = new CancellationTokenSource();
    private readonly object lifetime = new object();
    private bool closed;

    public readonly ConcurrentQueue<string> Incoming = new ConcurrentQueue<string>();
    public volatile string Error;

    public JavaRoomConnection(string host, int port)
    {
        outgoing.Enqueue("HELLO 2");
        sendReady.Release();
        _ = Task.Run(() => Run(host, port));
    }

    public void Send(string line)
    {
        lock (lifetime)
        {
            if (closed)
                return;
            if (outgoing.Count >= QueueLimit)
            {
                Error = "Server is not receiving input.";
                Dispose();
                return;
            }
            outgoing.Enqueue(line);
            sendReady.Release();
        }
    }

    private async Task Run(string host, int port)
    {
        try
        {
            socket.NoDelay = true;
            await socket.ConnectAsync(host, port).ConfigureAwait(false);
            using (NetworkStream stream = socket.GetStream())
            using (var reader = new StreamReader(stream, Encoding.ASCII))
            using (var writer = new StreamWriter(stream, Encoding.ASCII, 1024, leaveOpen: true))
            {
                Task send = Write(writer);
                Task receive = Read(reader);
                Task finished = await Task.WhenAny(send, receive).ConfigureAwait(false);
                try
                {
                    await finished.ConfigureAwait(false);
                    if (!stopping.IsCancellationRequested)
                        Error = "The Java server closed the connection.";
                }
                finally
                {
                    Dispose();
                    try { await Task.WhenAll(send, receive).ConfigureAwait(false); }
                    catch (Exception exception) when (exception is IOException ||
                        exception is OperationCanceledException || exception is ObjectDisposedException) { }
                }
            }
        }
        catch (Exception exception) when (exception is IOException ||
            exception is SocketException || exception is ObjectDisposedException ||
            exception is OperationCanceledException || exception is ArgumentException)
        {
            if (Error == null && !stopping.IsCancellationRequested)
                Error = exception.Message;
        }
        finally
        {
            lock (lifetime)
            {
                Dispose();
                sendReady.Dispose();
                stopping.Dispose();
            }
        }
    }

    private async Task Read(StreamReader reader)
    {
        string line;
        while ((line = await reader.ReadLineAsync().ConfigureAwait(false)) != null)
        {
            if (line.Length > 1024 || Incoming.Count >= QueueLimit)
                throw new IOException("Invalid room stream.");
            Incoming.Enqueue(line);
        }
    }

    private async Task Write(StreamWriter writer)
    {
        while (true)
        {
            await sendReady.WaitAsync(stopping.Token).ConfigureAwait(false);
            if (outgoing.TryDequeue(out string line))
            {
                await writer.WriteLineAsync(line).ConfigureAwait(false);
                await writer.FlushAsync().ConfigureAwait(false);
            }
        }
    }

    public void Dispose()
    {
        lock (lifetime)
        {
            if (closed)
                return;
            closed = true;
            stopping.Cancel();
            socket.Close();
        }
    }
}
