namespace Learn_IoT.Models;

// Student-facing projections exclude staff observations and other students' progress.
public record SeatView(int DeskNumber, int SeatNumber, bool IsOccupied, bool IsMine);
