using System;

namespace Escape4Now.Multiplayer
{
    // Match rules exchange messages through this small boundary, regardless of LAN or Relay.
    public interface IMatchMessageConnection : IDisposable
    {
        bool Closed { get; }
        void Send(string message);
        void Pump(Action<string> onMessage);

        // A full match update that the next one replaces. A connection that can skip a lost or late update,
        // instead of holding back everything after it, overrides this. Others just send it normally.
        void SendLatest(string message) => Send(message);
    }
}
