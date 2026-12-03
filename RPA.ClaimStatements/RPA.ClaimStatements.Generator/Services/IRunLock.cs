using System;

namespace RPA.ClaimStatements.Generator.Services
{
    // One import-and-generation run at a time across all containers, jobs and Web requests.
    public interface IRunLock
    {
        // Throws RunInProgressException when another run holds the lock.
        IRunLockHandle Acquire();
    }

    public interface IRunLockHandle : IDisposable
    {
        // Throws when the lock is no longer held, for example after the SQL session was lost.
        void EnsureHeld();
    }

    public class RunInProgressException : InvalidOperationException
    {
        public RunInProgressException()
            : base("Another claim statement run is in progress. Try again when it has finished.")
        {
        }
    }
}
