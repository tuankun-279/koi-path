using System;
using System.Collections.Generic;

namespace KoiPath.Game
{
    /// <summary>
    /// Everything that must be settled before play starts, one step after the other behind the launch screen (owner
    /// 2026-12-15: wait a little when the game opens, then play without interruption). The steps share
    /// <see cref="Budget"/> seconds; when it runs out the game goes on and the owner of each step must stay quiet
    /// until the next launch. Only frames the player could see count: time with the app paused under another screen
    /// (Play's update) does not. Plain C#, for the tests.
    /// </summary>
    public sealed class LaunchChecks
    {
        /// <summary>Longest wait for all the steps together, dialogs not counted (seconds).</summary>
        public const float Budget = 5f;
        /// <summary>One frame never counts for more than this, so a load hitch or a return from pause does not end the wait.</summary>
        public const float MaxFrame = 0.1f;

        sealed class Step
        {
            public Action Start;
            public Func<bool> Done;
            public Func<bool> DialogOpen;
            public float DialogLimit;
        }

        readonly List<Step> _steps = new List<Step>();
        readonly Action<bool> _finished;
        int _index;
        bool _started;
        float _dialog;

        /// <summary>The game may go on.</summary>
        public bool Finished { get; private set; }
        /// <summary>The wait ended because the budget ran out.</summary>
        public bool TimedOut { get; private set; }
        public float Waited { get; private set; }

        /// <param name="finished">Called once at the end; true when the budget ran out.</param>
        public LaunchChecks(Action<bool> finished) { _finished = finished; }

        /// <param name="dialogOpen">The step has a dialog up: the budget stops, and starts again when it closes.</param>
        /// <param name="dialogLimit">Longest wait for that dialog, in visible frames (a dialog that never reports back must not block the game).</param>
        public LaunchChecks Add(Action start, Func<bool> done, Func<bool> dialogOpen = null, float dialogLimit = float.PositiveInfinity)
        {
            _steps.Add(new Step { Start = start, Done = done, DialogOpen = dialogOpen, DialogLimit = dialogLimit });
            return this;
        }

        /// <summary>Call every frame with the unscaled frame time (0 to run the steps that finish at once).</summary>
        public void Tick(float dt)
        {
            if (Finished) return;
            dt = Math.Max(0f, Math.Min(dt, MaxFrame));
            while (_index < _steps.Count)
            {
                var step = _steps[_index];
                if (!_started) { _started = true; step.Start(); }
                if (!step.Done())
                {
                    if (step.DialogOpen != null && step.DialogOpen())
                    {
                        _dialog += dt;
                        if (_dialog >= step.DialogLimit) Finish(true);
                        return;
                    }
                    Waited += dt;
                    if (Waited >= Budget) Finish(true);
                    return;
                }
                // the player answered a dialog: the steps after it get the full wait again
                if (_dialog > 0) { _dialog = 0; Waited = 0; }
                _started = false;
                _index++;
            }
            Finish(false);
        }

        void Finish(bool timedOut)
        {
            Finished = true;
            TimedOut = timedOut;
            _finished?.Invoke(timedOut);
        }
    }
}
