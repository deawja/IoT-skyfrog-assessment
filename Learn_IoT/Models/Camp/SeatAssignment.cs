namespace Learn_IoT.Models;

// Desk numbers start at 1 and run across each row from left to right.
public class SeatAssignment
{
    public long SessionId { get; set; }
    public long StudentId { get; set; }
    public int DeskNumber { get; set; }
    public int SeatNumber { get; set; }

    public const int Columns = 4;
    public const int SeatsPerDesk = 2;
    public int Row => (DeskNumber - 1) / Columns + 1;
    public int Column => (DeskNumber - 1) % Columns + 1;
}
