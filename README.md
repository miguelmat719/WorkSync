##
# WorkSync
WorkSync is an offline-capable work order app for field service teams. Technicians create and update work orders without a connection. The app stores changes locally in SQLite and syncs them with a central server when a connection returns.
##

## Team
- Miguel Valle
- Dylan Lopez
- Matthew Smith
##

## Architecture

##

## Tech Stack
- Mobile: .NET MAUI, MVVM with CommunityToolkit.Mvvm, SQLite (sqlite-net-pcl)
- Server: ASP.NET Core minimal API, EF Core, SQLite
- Shared: WorkSync.Contracts class library
- Networking: Microsoft Dev Tunnels
##

## Running the Project
The app can currently run on Android, Windows, or Mac Catalyst.

To run the main project, run the following in your terminal:

```
dotnet run --project src/WorkSync.App
```

To open an android emulator to view the app, run the following in your terminal:
```
maui android emulator start
```

To run the API, run the following in your terminal:

```
cd src/WorkSync.Api
```

then run:

```
dotnet run --urls http://localhost:5050
```

To get the tunnel running, run the following in a terminal: 

```
devtunnel host worksync-miguel
```
##

## WorkOrder Domain Entity
| Field | Purpose |
|---|---|
| Id | Guid created on the device, avoids ID collisions offline |
| Title, Description, Status, AssignedTo | Work order data |
| LastModifiedUtc | Change tracking and conflict handling |
| ModifiedBy | Device or user ID for push sync and audit |
| IsDeleted | Tombstone flag for syncing deletes |
##

## Week 1 Progress Report - Planning and Setup
Chose WorkOrder as the domain entity |
Created the solution with Contracts, Api, and App projects |
Set up local SQLite in the MAUI app; work orders persist across restarts |
Set up the API with EF Core and SQLite |
Stubbed POST /pushChanges and GET /changes?since=timestamp |
Hosted the API through a persistent Dev Tunnel |
##

## Week 2 Progress Report - Local CRUD + changed tracking
Team:
- Dylan: helped with implementing crud operations, updating README
- Miguel: worked on implementing crud operations
- Matthew: worked on implementing change tracking mechanism

Specified progress made:
- made update, clear and delete functions and modified files such as WorkOrderDatabase.cs, MainViewModel.cs, and MainPage.xaml
- tested by updating a previous work order we had in the app, made a new work order, and deleted a previous work order.
- Checked the list to make sure work orders that were updated, changed, and ones that were deleted, went away. 
- In addition, exited out of the app, and re-ran the project to make sure that the updates were saved. 

Screenshots:
Device-ui-beforechange:![UI before](<docs/screenshots/Screenshot 2026-10-21 160758.png>)
Device-ui-afterchange: ![UI after](<docs/screenshots/Screenshot 2026-10-21 161522.png>)
Updated-device-tables-beforechange: ![DeviceTable before](<docs/screenshots/Screenshot 2026-10-21 161904.png>)
Updated-device-tables-afterchange/Device-change-tracking-evidence: ![DeviceTable after](<docs/screenshots/Screenshot 2026-10-21 161909.png>)
##

## Week 3 Progress Report - implement push endpoint + sending pending changes and clearing on success
Team:
Dylan: updated README and helped with testing the changes
Miguel: modified files to make sure the pending changes worked, also modified README
Matthew: implemented push endpoint

Specified progress made:
- implemented push endpoint
- tested the pending changes and it changing successfully on the app as well
- re-opened the app to make sure it saved

Screenshots:
- Database table before changes pushed
<img width="1290" height="1032" alt="Screenshot 2026-10-28 201818" src="https://github.com/user-attachments/assets/25fa70c2-029e-44f5-b198-41de59f21b67" />

- Pending changes waiting to sync
<img width="390" height="895" alt="image" src="https://github.com/user-attachments/assets/1302610c-2c55-4391-8935-358c04b3b821" />

- Pending changes successful push
<img width="390" height="895" alt="Screenshot 2026-10-28 201918" src="https://github.com/user-attachments/assets/043da69e-2e43-41f2-86b2-887d6f373b37" />

- Database after receiving changes
<img width="1290" height="1032" alt="image" src="https://github.com/user-attachments/assets/0a979d77-babd-4275-be57-70636cf4bd83" />

- Database after processing an update
<img width="1290" height="1032" alt="Screenshot 2026-10-28 202032" src="https://github.com/user-attachments/assets/25630773-0285-49d4-9560-f19e719a3ac4" />

## Week 4 Progress Report - implement pull endpoint, apply incoming changes and handling deletes
Team:
Matthew: implemented pull endpoint
Dylan: Updated README and added incoming changes on my mac to test sync now button
Miguel: updated code to some files to be able to test the handle deletes and helped with testing as well.

Screenshots:
- Server database before pull
<img width="1920" height="1032" alt="Screenshot 2026-11-04 113424" src="https://github.com/user-attachments/assets/2c2fc93d-472e-41d9-a607-4956fb289746" />

- Android before pull
<img width="389" height="892" alt="Screenshot 2026-11-04 111100" src="https://github.com/user-attachments/assets/b24695f3-f3ae-4fdf-b144-605116eefd65" />

- Android after pull
<img width="389" height="892" alt="Screenshot 2026-11-04 113526" src="https://github.com/user-attachments/assets/da088851-9ca1-4c5b-b878-52c189932f67" />

- Android from different device
<img width="1025" height="763" alt="Screenshot_2026-11-04_at_11 26 06_AM" src="https://github.com/user-attachments/assets/cda27acb-cf6b-48af-865b-0a0662bd3691" />

- Server database after download
<img width="1920" height="1032" alt="Screenshot 2026-11-04 113510" src="https://github.com/user-attachments/assets/3be30fac-3036-4275-81e5-88620d0e6087" />

## Week 5 Progress Report - implement chosen conflict strategy, add audit logging and add sync button and automatic sync
Team:
Matthew: added audit logging
Dylan: updated README and tested the automatic syncing on my device for offline vs online to make sure it worked, and helped implement the chosen conflict strategy which is last captured on device is accepted.
Miguel: modified files to implement conflict strategy and helped with testing as well.

Screenshots:
- Evidence of conflict strategy working
<img width="375" height="861" alt="Screenshot 2026-11-11 164922" src="https://github.com/user-attachments/assets/6a72e051-090c-43f4-8f23-81d769c39a6e" />
<img width="1026" height="772" alt="Screenshot_2026-11-11_at_4 50 04_PM" src="https://github.com/user-attachments/assets/5997dcb5-1751-46e1-a02f-724e84edabe9" />
  :the two devices hold different edits of the same order.
<img width="1920" height="1032" alt="Screenshot 2026-11-11 165137" src="https://github.com/user-attachments/assets/48582151-a93b-416f-a484-7354be7e9fba" />
  :older edit gets rejected and replaced.
<img width="1920" height="1032" alt="Screenshot 2026-11-11 165230" src="https://github.com/user-attachments/assets/6c703133-2904-4df1-84bd-a8df42571db5" />
  :the server kept the newer edit.

- Evidence of audit logging on device
<img width="1920" height="1032" alt="Screenshot 2026-11-11 162715" src="https://github.com/user-attachments/assets/9d2db13b-099a-459f-aba4-fc010e425809" />

- Evidence of audit logging synced to server
<img width="1920" height="1032" alt="Screenshot 2026-11-11 163045" src="https://github.com/user-attachments/assets/01bc3ae4-ecac-415b-9d42-42247206a390" />

- Evidence of automatic sync attempt both (online and offline)
<img width="375" height="861" alt="Screenshot 2026-11-11 164133" src="https://github.com/user-attachments/assets/e135efbf-6290-473a-bb82-bf9a65053531" />
<img width="375" height="861" alt="Screenshot 2026-11-11 164159" src="https://github.com/user-attachments/assets/70490ec3-3379-4ca7-b464-34de95bb99c0" />


