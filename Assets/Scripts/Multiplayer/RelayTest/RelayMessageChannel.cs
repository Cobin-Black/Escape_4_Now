using System;
using System.Collections.Generic;
using System.Text;
using Unity.Collections;
using Unity.Netcode;

namespace Escape4Now.Multiplayer.RelayTesting
{
    // Adapts Relay messages to the shared match messages used by all four modes.
    // It owns no player, dice, inventory, or map-generation rules.
    public sealed class RelayMessageChannel : IMatchMessageConnection
    {
        public const string MessageName = "e4n.race.state.v1";
        private static readonly Encoding TextEncoding = new UTF8Encoding(false, true);
        private readonly Queue<string> incoming = new Queue<string>();
        private readonly NetworkManager network;
        private readonly ulong remote;
        private readonly int latestLimitBytes;
        private int queuedBytes;
        // Numbers on full match updates, so a late one never replaces a newer one.
        private int latestSent, latestReceived;
        // How far back a numbered update can be and still count as late. Anything older means the other side
        // started counting again (a new match), so it is accepted.
        private const int LateWindow = 1000;
        // First byte of every message: a normal message, or a numbered full match update.
        private const byte NormalMessage = 0, LatestUpdate = 1;
        public bool Closed { get; private set; }

        // Bind this message queue to one remote client on the scene's network manager. Full match updates
        // up to latestLimitBytes (after compressing) skip lost packets instead of waiting for them.
        public RelayMessageChannel(NetworkManager network, ulong remote, int latestLimitBytes = 1150)
        {
            this.network = network;
            this.remote = remote;
            this.latestLimitBytes = latestLimitBytes;
        }

        // Encode a bounded match message, compress it, and use reliable delivery that can split large updates.
        // Match updates are repetitive text, so compressing them cuts a Race update from about six network
        // packets to two. Fewer packets means less waiting when one is lost or the connection is slow.
        public void Send(string message) => Write(message, false);

        // A full match update the next one replaces. Small ones go without guaranteed delivery: a lost packet
        // is simply skipped, since another update follows a moment later, instead of holding back every update
        // behind it until it is sent again. That wait is what made guests stutter on busy networks.
        // Larger ones (Race) still use guaranteed delivery. Either way they are numbered, so a late one is ignored.
        public void SendLatest(string message) => Write(message, true);

        private void Write(string message, bool latest)
        {
            if (Closed) return;
            byte[] bytes = TextEncoding.GetBytes(message);
            if (bytes.Length < 1 || bytes.Length > LanConnection.MaxMessageBytes) throw new ArgumentException("Match message is too large.");
            byte[] packed = Compress(bytes);
            using var writer = new FastBufferWriter(packed.Length + sizeof(byte) + sizeof(int) * 2, Allocator.Temp);
            writer.WriteValueSafe(latest ? LatestUpdate : NormalMessage);
            writer.WriteValueSafe(latest ? ++latestSent : 0);
            writer.WriteValueSafe(packed.Length);
            writer.WriteBytesSafe(packed);
            if (latest && writer.Length <= latestLimitBytes)
            {
                try
                {
                    network.CustomMessagingManager.SendNamedMessage(MessageName, remote, writer, NetworkDelivery.UnreliableSequenced);
                    return;
                }
                // Too big for one packet on this connection after all: send it the guaranteed way below.
                catch (OverflowException) { }
            }
            network.CustomMessagingManager.SendNamedMessage(MessageName, remote, writer, NetworkDelivery.ReliableFragmentedSequenced);
        }

        // Check the packet size and queue limit before unpacking, decoding and accepting a match message.
        public void Receive(FastBufferReader reader)
        {
            if (Closed) return;
            try
            {
                if (!reader.TryBeginRead(sizeof(byte) + sizeof(int) * 2)) { Dispose(); return; }
                reader.ReadValueSafe(out byte kind);
                reader.ReadValueSafe(out int number);
                reader.ReadValueSafe(out int length);
                if (kind != NormalMessage && kind != LatestUpdate) { Dispose(); return; }
                if (length < 1 || length > LanConnection.MaxMessageBytes || reader.Length - reader.Position != length) { Dispose(); return; }
                var packed = new byte[length];
                reader.ReadBytesSafe(ref packed, length);
                if (kind == LatestUpdate)
                {
                    // A newer update already arrived, so this late one is out of date.
                    if (number <= latestReceived && latestReceived - number < LateWindow) return;
                    latestReceived = number;
                }
                byte[] bytes = Decompress(packed);
                if (bytes == null || queuedBytes + bytes.Length > LanConnection.MaxMessageBytes * 4) { Dispose(); return; }
                incoming.Enqueue(TextEncoding.GetString(bytes));
                queuedBytes += bytes.Length;
            }
            catch (Exception error) when (error is DecoderFallbackException || error is OverflowException
                || error is System.IO.InvalidDataException)
            { Dispose(); }
        }

        private static byte[] Compress(byte[] bytes)
        {
            using var output = new System.IO.MemoryStream();
            using (var deflate = new System.IO.Compression.DeflateStream(output, System.IO.Compression.CompressionLevel.Fastest, true))
                deflate.Write(bytes, 0, bytes.Length);
            return output.ToArray();
        }

        // Unpack a message, refusing anything that would grow past the normal message limit.
        private static byte[] Decompress(byte[] packed)
        {
            using var input = new System.IO.MemoryStream(packed);
            using var deflate = new System.IO.Compression.DeflateStream(input, System.IO.Compression.CompressionMode.Decompress);
            using var output = new System.IO.MemoryStream();
            var buffer = new byte[4096];
            int read;
            while ((read = deflate.Read(buffer, 0, buffer.Length)) > 0)
            {
                if (output.Length + read > LanConnection.MaxMessageBytes) return null;
                output.Write(buffer, 0, read);
            }
            return output.Length > 0 ? output.ToArray() : null;
        }

        public void Pump(Action<string> onMessage)
        {
            // Limit per-frame work just as the LAN connection does.
            for (int i = 0; i < 32 && !Closed && incoming.Count > 0; i++)
            {
                string message = incoming.Dequeue();
                queuedBytes -= TextEncoding.GetByteCount(message);
                onMessage(message);
            }
        }

        // Stops using this channel without touching the connection, so the room survives a rematch reload.
        public void Detach()
        {
            Closed = true;
            incoming.Clear();
            queuedBytes = 0;
        }

        // Close this channel once and release queued messages and its owned connection.
        public void Dispose()
        {
            if (Closed) return;
            Closed = true;
            incoming.Clear();
            queuedBytes = 0;
            if (network == null || !network.IsListening || network.ShutdownInProgress) return;
            if (network.IsServer)
            {
                if (network.ConnectedClients.ContainsKey(remote)) network.DisconnectClient(remote, "Match channel closed.");
            }
            else network.Shutdown();
        }
    }
}
