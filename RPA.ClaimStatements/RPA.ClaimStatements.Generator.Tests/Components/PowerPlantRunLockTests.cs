using System;
using System.Collections.Generic;
using Moq;
using NUnit.Framework;
using RPA.ClaimStatements.Generator.Components;
using RPA.ClaimStatements.Generator.Components.FuelTank;
using RPA.ClaimStatements.Generator.Components.PumpingStation;
using RPA.ClaimStatements.Generator.Components.TrackingStation;
using RPA.ClaimStatements.Generator.Components.Turbine;
using RPA.ClaimStatements.Generator.Context;
using RPA.ClaimStatements.Generator.Models.Generation;
using RPA.ClaimStatements.Generator.Services;

namespace RPA.ClaimStatements.Generator.Tests.Components
{
    [TestFixture]
    public class PowerPlantRunLockTests
    {
        List<string> events;
        Mock<IRunLock> runLock;
        Mock<IRunLockHandle> handle;
        Mock<IPumpingStation> imports;
        Mock<IFuelTank> fuel;
        Mock<ITurbine> turbine;
        Mock<ITrackingStation> tracking;
        PowerPlant plant;

        [SetUp]
        public void SetUp()
        {
            events = new List<string>();
            var db = new Mock<IClaimStatementsContext>();
            db.Setup(context => context.CanConnect()).Returns(true);
            handle = new Mock<IRunLockHandle>();
            handle.Setup(h => h.Dispose()).Callback(() => events.Add("release"));
            runLock = new Mock<IRunLock>();
            runLock.Setup(l => l.Acquire()).Callback(() => events.Add("acquire")).Returns(handle.Object);
            imports = new Mock<IPumpingStation>();
            imports.Setup(i => i.Activate()).Callback(() => events.Add("import"));
            fuel = new Mock<IFuelTank>();
            fuel.Setup(f => f.Fill("BPS", 5, true)).Callback(() => events.Add("fill"));
            turbine = new Mock<ITurbine>();
            turbine.Setup(t => t.Generate(It.IsAny<Request[]>(), "BPS")).Callback(() => events.Add("generate"));
            tracking = new Mock<ITrackingStation>();
            tracking.Setup(t => t.Report()).Callback(() => events.Add("report"));
            var configuration = new Mock<IConfigurationService>();
            configuration.Setup(c => c.IsActive("Generation")).Returns(true);
            plant = new PowerPlant(db.Object, imports.Object, fuel.Object, turbine.Object, tracking.Object,
                configuration.Object, Mock.Of<IFolderService>(), runLock.Object);
        }

        [Test]
        public void Activate_HoldsTheLockForImportsAndGeneration_AndReleasesItBeforeReporting()
        {
            plant.Activate("BPS", 5);

            Assert.That(events, Is.EqualTo(new[] { "acquire", "import", "fill", "generate", "release", "report" }));
        }

        [Test]
        public void Activate_WhenAnotherRunHoldsTheLock_DoesNoWork()
        {
            runLock.Setup(l => l.Acquire()).Throws(new RunInProgressException());

            Assert.Throws<RunInProgressException>(() => plant.Activate("BPS", 5));

            imports.Verify(i => i.Activate(), Times.Never);
            fuel.Verify(f => f.Fill(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<bool>()), Times.Never);
            tracking.Verify(t => t.Report(), Times.Never);
        }

        [Test]
        public void Activate_WhenTheLockIsLost_StopsBeforeGeneratingAndStillReleases()
        {
            handle.Setup(h => h.EnsureHeld()).Throws(new InvalidOperationException("lost"));

            Assert.Throws<InvalidOperationException>(() => plant.Activate("BPS", 5));

            fuel.Verify(f => f.Fill(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<bool>()), Times.Never);
            Assert.That(events, Does.Contain("release"));
        }
    }
}
