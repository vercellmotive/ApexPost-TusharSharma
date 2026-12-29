using ApexPost.Branch.Models;
using ApexPost.Client;

namespace ApexPost.Branch.Services;

/// <summary>Why an import ended, and for <see cref="ImportEnding.Stopped"/> at which line of the file.</summary>
public sealed record ImportResult(ImportEnding Ending, int Line = 0);

public enum ImportEnding
{
    /// <summary>Every row that could be sent has its answer.</summary>
    Finished,

    Cancelled,

    /// <summary>At the first error, because the person chose that.</summary>
    Stopped,
}

/// <summary>Sends the rows of a CSV file to the API, one after the other in the order of the file, and notes each answer at its row.</summary>
public static class ShipmentImporter
{
    /// <summary>
    /// Sends the rows that can be sent. A cancelled call is broken off, so nobody waits for a slow server. A server that is gone
    /// ends the import with its exception.
    /// </summary>
    /// <param name="rows">All rows of the file, also those that are not valid.</param>
    /// <param name="stopAtFirstError">Stop at a row that is not valid or that the API refuses, instead of going on with the next.</param>
    /// <param name="create">The call that makes one shipment.</param>
    /// <param name="answered">Called after each row the API has answered.</param>
    public static async Task<ImportResult> RunAsync(
        IEnumerable<CsvRow> rows,
        bool stopAtFirstError,
        Func<CreateShipmentRequest, CancellationToken, Task> create,
        Action<CsvRow> answered,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(create);
        ArgumentNullException.ThrowIfNull(answered);

        // After a stop, Import goes on behind the error it stopped at. So the rows before the first one to send do not count.
        var waiting = new Queue<CsvRow>(rows.OrderBy(row => row.Line).SkipWhile(row => !row.CanBeSent));
        try
        {
            while (waiting.Any(row => row.CanBeSent))
            {
                var row = waiting.Dequeue();
                if (row.CanBeSent)
                {
                    if (cancellationToken.IsCancellationRequested || !await SendAsync(row, create, cancellationToken))
                    {
                        return new ImportResult(ImportEnding.Cancelled);
                    }

                    answered(row);
                }

                if (stopAtFirstError && row.State != CsvRowState.Imported && waiting.Any(next => next.CanBeSent))
                {
                    return new ImportResult(ImportEnding.Stopped, row.Line);
                }
            }

            return new ImportResult(ImportEnding.Finished);
        }
        finally
        {
            foreach (var row in rows.Where(row => row.State == CsvRowState.Ready))
            {
                row.State = CsvRowState.NotSent;
            }
        }
    }

    /// <summary>False when it was cancelled before the answer came.</summary>
    private static async Task<bool> SendAsync(CsvRow row, Func<CreateShipmentRequest, CancellationToken, Task> create, CancellationToken cancellationToken)
    {
        row.State = CsvRowState.Sending;
        try
        {
            await create(row.Request!, cancellationToken);
            (row.State, row.Reason) = (CsvRowState.Imported, null);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            (row.State, row.Reason) = (CsvRowState.NoAnswer, "Cancelled before the server answered, so it may have been created. Sending it again is safe: the server refuses a second one.");
            return false;
        }
        catch (DataServiceException exception) when (exception.Kind == ServiceErrorKind.Conflict)
        {
            (row.State, row.Reason) = (CsvRowState.Duplicate, exception.Message);
        }
        catch (DataServiceException exception) when (exception.Kind is ServiceErrorKind.Validation or ServiceErrorKind.Forbidden)
        {
            var details = string.Join(" ", exception.FieldErrors.Values);
            (row.State, row.Reason) = (CsvRowState.Refused, details.Length > 0 ? details : exception.Message);
        }
        catch (DataServiceException exception)
        {
            // Without an answer nobody knows whether this row arrived. The other errors say that it was not looked at.
            var unanswered = exception.Kind is ServiceErrorKind.Unreachable or ServiceErrorKind.Server;
            (row.State, row.Reason) = (unanswered ? CsvRowState.NoAnswer : CsvRowState.NotSent, exception.Message);
            throw;
        }

        return true;
    }
}
