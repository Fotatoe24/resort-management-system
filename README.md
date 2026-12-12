# Resort Management System

A Windows desktop app for running a resort's front desk: reservations, check-in, guest stays, billing and check-out, with a point-of-sale for the restaurant and bar.

Built with VB.NET (Windows Forms, .NET Framework 4.5.2), a Microsoft Access database, and Crystal Reports for receipts.

## Features

- Staff login and user management
- Front desk view of rooms and their status
- Reservations and bookings
- Guest records
- During-stay charges, guest folio, billing and payment types
- Check-out with a printed receipt (Crystal Reports)
- Restaurant and bar point-of-sale
- Room and booking reports

## Requirements

- Windows
- Visual Studio 2015 or later, with Visual Basic
- .NET Framework 4.5.2
- SAP Crystal Reports for Visual Studio (runtime and designer)

## Running it

1. Open `resort management.sln` in Visual Studio.
2. Set the platform to **x86**, because the Microsoft Jet 4.0 database engine is 32-bit only.
3. Add the database: the app reads `bin\Debug\database\resortDb.mdb`. **It is not included in this repo** because it may hold real records, so you need your own copy of it.
4. Press **F5**.

## Project structure

| File | Purpose |
|---|---|
| `log_in_form.vb`, `user_form.vb` | Login and user accounts |
| `main_form.vb`, `front_desk.vb` | Main menu and room overview |
| `reservations.vb`, `Reservation_form.vb`, `booking_form.vb` | Reservations and bookings |
| `guest_form.vb`, `during_stay.vb`, `folio.vb` | Guests and their charges |
| `billing_form.vb`, `payment_Type.vb`, `checkout_form.vb` | Billing and check-out |
| `pos.vb`, `posv2.vb`, `resto_bar.vb` | Restaurant and bar POS |
| `*.rpt`, `crystal_form.vb`, `print.vb` | Crystal Reports receipts and printing |
| `connection.vb` | Database connection |
