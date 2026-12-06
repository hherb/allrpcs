using System;
using System.Runtime;
using Godot;

namespace Allrpcs.Game;

/// <summary>Observes a script launch and the shutdown autoload's TreeExited signal.</summary>
public sealed partial class SmokeHarnessShutdownProbe : Node
{
    private string mode = string.Empty;
    private bool expectGuard;
    private bool verified;
    private int frames;

    public override void _Ready()
    {
        mode = System.Environment.GetEnvironmentVariable("ALLRPCS_SMOKE_SHUTDOWN_PROBE") ?? string.Empty;
        if (mode is not ("guarded" or "deadline" or "inert"))
        {
            throw new InvalidOperationException("Unknown smoke shutdown probe mode: " + mode);
        }

        expectGuard = mode != "inert";
    }

    public override void _Process(double delta)
    {
        if (++frames < 5)
        {
            return;
        }

        CheckDeadline? guard = GetNodeOrNull<CheckDeadline>("/root/CheckDeadline");
        if ((guard is not null) != expectGuard
            || (guard is not null && guard.IsProcessing() != (mode == "deadline")))
        {
            throw new InvalidOperationException("Smoke shutdown guard/deadline lifetime differs: " + mode);
        }

        if (guard is not null)
        {
            // Capture only values: this probe's native node has already exited at this signal.
            string expectedMode = mode;
            guard.TreeExited += () => VerifyProtection(expectedMode, true);
        }

        verified = true;
        SetProcess(false);
        GetTree().Quit();
    }

    public override void _ExitTree()
    {
        if (verified && !expectGuard)
        {
            VerifyProtection(mode, false);
        }
    }

    private static void VerifyProtection(string expectedMode, bool expectedGuard)
    {
        if ((GCSettings.LatencyMode == GCLatencyMode.NoGCRegion) != expectedGuard)
        {
            throw new InvalidOperationException("Smoke shutdown protection did not match: " + expectedMode);
        }

        GD.Print("PASS: smoke shutdown probe: " + expectedMode);
    }
}
