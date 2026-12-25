using System.ComponentModel.DataAnnotations;
using Learn_IoT.Models;

namespace Learn_IoT.Contracts;

public record ReserveSeat(
    [Range(1, 1000)] int DeskNumber,
    [Range(1, SeatAssignment.SeatsPerDesk)] int SeatNumber);
