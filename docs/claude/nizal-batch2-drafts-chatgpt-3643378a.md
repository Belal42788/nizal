# Nizal batch 2 draft - ChatGPT (item 1 only), generated against NoisyChain/Sakuga-Engine @ 9498cab


C#
private string[] CreateAddressesList(uint length, bool isSpectator = false)
{
    string[] temp = new string[length];

    for (int i = 0; i < temp.Length; ++i)
    {
        string address = isSpectator
            ? spectatorConnections[i].IPField.Text.Trim()
            : playerConnections[i].IPField.Text.Trim();

        if (string.IsNullOrEmpty(address))
        {
            GD.PushWarning(
                $"{(isSpectator ? "Spectator" : "Player")} {i + 1} IP field is empty or invalid. Using fallback: 127.0.0.1.");
            temp[i] = "127.0.0.1";
        }
        else if (!System.Net.IPAddress.TryParse(address, out System.Net.IPAddress parsedAddress)
                 || parsedAddress.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork)
        {
            GD.PushWarning(
                $"{(isSpectator ? "Spectator" : "Player")} {i + 1} IP field contains invalid input '{address}'. Using fallback: 127.0.0.1.");
            temp[i] = "127.0.0.1";
        }
        else
        {
            temp[i] = address;
        }
    }

    return temp;
}

private ushort[] CreatePortsList(uint length, bool isSpectator = false)
{
    ushort[] temp = new ushort[length];

    for (int i = 0; i < temp.Length; ++i)
    {
        string port = isSpectator
            ? spectatorConnections[i].PortField.Text.Trim()
            : playerConnections[i].PortField.Text.Trim();

        if (ushort.TryParse(port, out ushort parsedPort) && !string.IsNullOrEmpty(port))
        {
            temp[i] = parsedPort;
        }
        else
        {
            GD.PushWarning(
                $"{(isSpectator ? "Spectator" : "Player")} {i + 1} port field contains empty or invalid input '{port}'. Using fallback: 0.");
            temp[i] = 0;
        }
    }

    return temp;
}

Other file changes: None required.

ChatGPT is AI and can make mistakes. Check important info.
Latest response




Think
