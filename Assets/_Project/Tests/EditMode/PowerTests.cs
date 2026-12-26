using BeyondTheLastStar.Core.Power;
using NUnit.Framework;

namespace BeyondTheLastStar.Tests
{
    public class PowerTests
    {
        [Test]
        public void LightSwitchIsImmediateAndOnlyMainTripFlickers()
        {
            var grid = new PowerGrid();
            grid.Request(Switch.Lights, grid.State, true);
            Assert.AreEqual(0, grid.LampLevel(0));
            grid.Request(Switch.Economy, grid.State, true);
            Assert.IsTrue(grid.Tripped);
            Assert.AreEqual(0, grid.LampLevel(0));
            grid.Restart();
            grid.Request(Switch.Economy, grid.State, true);
            grid.Step(.15f);
            float dip = grid.LampLevel(0);
            grid.Step(.1f);
            Assert.Greater(grid.LampLevel(0), dip);
            var remote = new PowerGrid();
            remote.Restore(grid.State, grid.Recovery);
            Assert.AreEqual(grid.LampLevel(1), remote.LampLevel(1));
            grid.Step(1);
            for (int i = 0; i < 4; i++) Assert.AreEqual(0, grid.LampLevel(i));
            grid.Restart();
            Assert.AreEqual(1, grid.LampLevel(3));
        }

        [Test]
        public void TripIsLatchedUntilRestart()
        {
            var g = new PowerGrid();
            Assert.AreEqual(90, g.Draw);
            Assert.IsTrue(g.Request(Switch.Economy, g.State, true));
            Assert.IsTrue(g.Tripped);
            Assert.IsFalse(g.Gravity || g.Lights || g.Machinery);
            Assert.AreEqual(0, g.Draw);
            Assert.IsFalse(g.Request(Switch.Lights, g.State, true));
            Assert.IsTrue(g.Request(Switch.Restart, g.State, true));
            Assert.AreEqual(100, g.Supply);
            Assert.IsTrue(g.Gravity && g.Lights && g.Machinery);
        }

        [Test]
        public void ShedLoadBeforeReducingOutput()
        {
            var g = new PowerGrid();
            g.Request(Switch.Machinery, g.State, true);
            g.Request(Switch.Economy, g.State, true);
            Assert.AreEqual(55, g.Draw);
            Assert.AreEqual(60, g.Supply);
            Assert.IsTrue(g.Gravity && g.Lights && !g.Machinery);
            g.Request(Switch.Machinery, g.State, true);
            Assert.IsTrue(g.Tripped);
        }

        [Test]
        public void NoRemoteOrStaleSwitching()
        {
            var g = new PowerGrid();
            byte first = g.State;
            Assert.IsFalse(g.Request(Switch.Lights, first, false));
            Assert.IsFalse(g.Request((Switch)99, first, true));
            Assert.IsTrue(g.Request(Switch.Lights, first, true));
            Assert.IsFalse(g.Request(Switch.Lights, first, true));
            Assert.IsFalse(g.Lights);
        }

        [Test]
        public void FailsafeSurvivesFurtherSwitching()
        {
            var g = new PowerGrid();
            g.Request(Switch.Gravity, g.State, true);
            g.Step(15);
            g.Request(Switch.Lights, g.State, true);
            var peer = new PowerGrid();
            peer.Restore(g.State, g.Recovery);
            Assert.IsFalse(peer.Gravity);
            Assert.AreEqual(5, peer.Recovery);
            g.Step(5);
            Assert.IsTrue(g.Gravity);
            Assert.AreEqual(0, g.Recovery);
        }
    }
}
