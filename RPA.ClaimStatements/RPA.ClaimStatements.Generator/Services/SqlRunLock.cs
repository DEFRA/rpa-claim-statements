using System;
using System.Data;
using Microsoft.Data.SqlClient;

namespace RPA.ClaimStatements.Generator.Services
{
    // A SQL Server application lock owned by a dedicated session. The lock is freed when the handle is disposed and
    // also automatically when the session ends, so a crashed or restarted container never leaves a stale lock.
    public sealed class SqlRunLock : IRunLock
    {
        const string Resource = "CSG-run";

        public IRunLockHandle Acquire()
        {
            var connection = new SqlConnection(ClaimStatementsConnectionString.Resolve());
            try
            {
                connection.Open();
                using (var command = new SqlCommand("sp_getapplock", connection) { CommandType = CommandType.StoredProcedure })
                {
                    command.Parameters.AddWithValue("@Resource", Resource);
                    command.Parameters.AddWithValue("@LockMode", "Exclusive");
                    command.Parameters.AddWithValue("@LockOwner", "Session");
                    command.Parameters.AddWithValue("@LockTimeout", 0);
                    var result = command.Parameters.Add("@Result", SqlDbType.Int);
                    result.Direction = ParameterDirection.ReturnValue;
                    command.ExecuteNonQuery();

                    // 0 and 1 mean granted; -1 means the lock is held by another session.
                    if ((int)result.Value == -1)
                    {
                        throw new RunInProgressException();
                    }
                    if ((int)result.Value < 0)
                    {
                        throw new InvalidOperationException("The run lock could not be acquired (sp_getapplock returned " + result.Value + ").");
                    }
                }
                return new Handle(connection);
            }
            catch
            {
                connection.Dispose();
                throw;
            }
        }

        sealed class Handle : IRunLockHandle
        {
            readonly SqlConnection connection;

            public Handle(SqlConnection connection) => this.connection = connection;

            public void EnsureHeld()
            {
                using (var command = new SqlCommand("SELECT APPLOCK_MODE('public', @Resource, 'Session')", connection))
                {
                    command.Parameters.AddWithValue("@Resource", Resource);
                    if ((command.ExecuteScalar() as string) != "Exclusive")
                    {
                        throw new InvalidOperationException("The run lock was lost during the run (the SQL session was reset).");
                    }
                }
            }

            public void Dispose()
            {
                try
                {
                    using (var command = new SqlCommand("sp_releaseapplock", connection) { CommandType = CommandType.StoredProcedure })
                    {
                        command.Parameters.AddWithValue("@Resource", Resource);
                        command.Parameters.AddWithValue("@LockOwner", "Session");
                        command.ExecuteNonQuery();
                    }
                }
                catch (Exception error) when (error is SqlException || error is InvalidOperationException)
                {
                    // A broken session has already released the lock; do not hide the original failure.
                }
                finally
                {
                    connection.Dispose();
                }
            }
        }
    }
}
