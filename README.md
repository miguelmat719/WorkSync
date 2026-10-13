WorkSync
WorkSync is an offline-capable work order app for field service teams. Technicians create and update work orders without a connection. The app stores changes locally in SQLite and syncs them with a central server when a connection returns.

Team
Miguel Valle: API, database, Dev Tunnel
Dylan Lopez: README, MAUI project
[Partner name]: MAUI app on Mac Catalyst

Tech Stack
Mobile: .NET MAUI, MVVM with CommunityToolkit.Mvvm, SQLite (sqlite-net-pcl)
Server: ASP.NET Core minimal API, EF Core, SQLite
Shared: WorkSync.Contracts class library
Networking: Microsoft Dev Tunnels

Domain Entity: WorkOrder
| Field | Purpose |
|---|---|
| Id | Guid created on the device, avoids ID collisions offline |
| Title, Description, Status, AssignedTo | Work order data |
| LastModifiedUtc | Change tracking and conflict handling |
| ModifiedBy | Device or user ID for push sync and audit |
| IsDeleted | Tombstone flag for syncing deletes |

Week 1 Progress: Planning and Setup
[x] Chose WorkOrder as the domain entity
[x] Created the solution with Contracts, Api, and App projects
[x] Set up local SQLite in the MAUI app; work orders persist across restarts
[x] Set up the API with EF Core and SQLite
[x] Stubbed POST /pushChanges and GET /changes?since=timestamp
[x] Hosted the API through a persistent Dev Tunnel

Running the Project
API: cd src/WorkSync.Api then dotnet run --urls http://localhost:5050
Tunnel: devtunnel host worksync-miguel
App: run WorkSync.App on Android, Windows, or Mac Catalyst
