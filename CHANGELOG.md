# Changelog

Release notes for RemoteAppClient, newest first. Each section is what the README's "What's New" said at
the time of that release; the GitHub release pages carry the same text together with the artifacts.

## What's New in 3.2.0

**File copies that survive a dropped link, TightVNC 2.8.91, and .NET 10.0.16.** Every component **3.2.0.0**; no
schema change. Update the server first; the agent and the `vnc` package work in either order. When both are on
a channel, the server offers `vnc` first, so a device that comes online then gets TightVNC 2.8.91 before the new
agent - which is fine: a 3.1 agent with 2.8.91 keeps working and only keeps re-creating the old, empty log folder
until it is updated. To have the agent first anyway, put the `agent` package on the channel, and the `vnc`
package once the devices report 3.2.0.
- A file copy rides out a dropped tunnel. When the session is lost (no connection, a transfer cut midway, or 403
  because the device cleared its file tokens with the tunnel) the file window opens a new session - tunnel,
  forward, token - and goes on: up to four tries, 3, 10, 20 and 30 seconds apart, only while the device is
  online. The interrupted file starts again; folder listings and creation are retried too. Before this the
  window had no way back and had to be closed and opened again.
- An error about one file (locked, denied, missing, a folder nested too deep) is counted and the copy goes on
  with the rest; the end message gives the count and the last error. One locked file used to stop the whole
  selection.
- A download is written to a side file next to the target and put in place only when complete, so a failed one
  leaves whatever was there. A failed upload no longer deletes the file on the device either (it used to, which
  lost the original on an overwrite).
- Opening a folder on the device after a lost session reconnects once and lists it again by itself. Deleting,
  renaming and making a folder reconnect once and ask to try again; they are not replayed, since whether they
  ran is not known. A second copy while one runs is refused.
- A port forward the agent refuses no longer closes the console's broker pipe, which dropped every other
  forward with it - a running copy included.
- The copy bar shows size, speed over the last three seconds (a stall shows as zero) and time left, refreshed
  four times a second, readable in the dark theme too.
- The agent's 30-minute idle timeout counts an established loopback connection to the VNC server or the file
  service as activity, so a long copy or VNC session is not cut while in use. A VNC viewer left open now keeps
  the session (and the device awake) until it is closed.
- TightVNC 2.8.91: fixes the R6025 crash when switching to the secure desktop (UAC, Ctrl+Alt+Del), a hang after
  which the desktop could only be shared again by restarting the service, and several viewer and file-transfer
  issues. It keeps its own service log in `C:\ProgramData\TightVNC2-Logs\Service` (a protected folder it makes
  itself, rotated at every start, five copies), and its installer removes the old logs in `C:\ProgramData\TightVNC`
  but leaves the empty folder. With 2.8.91 or later installed the agent no longer makes, secures or rotates the
  old folder, and removes it once it is empty (a folder that still holds anything, or a link in its place, is
  left alone); with an older TightVNC it does as before. The console's verbose-logging message names both places.
- Setting up an authenticator no longer "expires" for a slow new user: while it is not confirmed, a sign-in
  hands out the secret already on record instead of a new one, and the first confirmation takes a code about a
  minute old (sign-in keeps the tighter window). A refused code says so in plain words, and a password change
  that went through is not attempted twice.
- .NET 10.0.16 (`Microsoft.Extensions.Hosting`, `System.ServiceProcess.ServiceController`,
  `System.Security.Cryptography.ProtectedData`), MySqlConnector 3.0.0, QRCoder 1.9.0, Avalonia 12.2.1.
- The project has a website: https://v1k70rk4.github.io/RemoteAppClient/ (MkDocs Material, GitHub Pages);
  `deploy/KEYS.md` describes the current release only.

## What's New in 3.1.0

**Session passwords, bastion listen rights, device-bound commands, and a console that keeps up.** Every
component **3.1.0.0**; no schema change.
- The console's stat cards (all / online / offline / awaiting approval) are filter buttons: a click narrows the
  list to what the card counts, the active card is marked, a second click or the "all" card shows everything
  again. The status dropdown and the cards do not stack: choosing one clears the other.
- Enter in the device search box no longer signs in again. The sign-in button stayed the window's default
  button after sign-in, so Enter in any field of the shell pressed it: with a password sign-in the shell was
  built a second time over the first (a new header and sidebar on every Enter), with a Windows Hello sign-in
  each Enter counted as a failed password sign-in. A hidden button no longer takes Enter, and the shell has no
  default button.
- A row tooltip ("Supervisor: …", a sign-in lock, a flaky link) no longer gets stuck above every window. The
  ten-second refresh rebuilt the rows under an open tooltip, which then belonged to no row and was never closed
  until the console exited; the list now closes it before the rows are rebuilt and when the mouse leaves. The
  same tooltip also outlives the console losing the active window to one that does not cover the list (a
  viewer or another program's dialog coming up while the pointer rests on a row) and the view being hidden;
  the list now closes it on those too, and a refresh tick that finds the pointer off the list or the console
  inactive closes whatever is left. A second bubble with the same texts turned out to be
  WinForms' own tip for the row that has the keyboard focus, which closes only when the focus moves - never
  when the row is rebuilt or filtered away under it, so it stayed on a filtered list next to the other one.
  Every tooltip of the console now lives ten seconds at most: the main window sweeps its tooltip windows once
  a second, closes one that has been up for ten seconds and all of them the moment the console loses the
  active window, and the list closes the keyboard tip with its own.
- The agent takes a rollout of several packages one after the other. It ran one update at a time and dropped
  what arrived meanwhile, so a console + agent + updater rollout left every device with the first package only,
  the rest ten minutes later when the server offered them again; now the newest command per component waits
  its turn and runs in the server's order, the agent's own package last.
- A sleeping device's answer reaches the console. A queued open-tunnel was re-signed with a new nonce at the
  device's wake, while the console waited on the nonce it was given at the request: the device let the operator
  in and the console reported a timeout. The nonce now stays with the command; only the timestamp and the
  signature are fresh at each delivery.
- The session's VNC password is not rotated under a running session. The first VNC open past the hour chose a
  new password, which the agent sets by restarting the VNC server - under the operator whose session was still
  running. The agent now reports whether its tunnel carries the VNC forward (`tunnelVncActive`), and a device
  reporting it up keeps its password (a file-only tunnel reports none, an older agent reports nothing
  and keeps the hour rule); the next open after that report has stopped renews it. The decision is logged.
- The stat cards count the devices the search box and the group dropdown narrow to, so a card's number is the
  rows it filters to; the cards take the keyboard too (Tab, Space, Enter), and re-picking "any status" in the
  dropdown clears an active card.
- The agent applies a rollout's packages in order even when its own package arrived first: after the minute's
  grace it runs whatever arrived meanwhile and comes earlier in the order (VNC, console, updater), its own
  package last, since that one restarts the process.
- A command's nonce is chosen at the enqueue, not at the first delivery, so a device connecting in between
  cannot deliver the same row under a nonce of its own.
- The server update helper (`deploy/steps/10-selfupdate.sh`) wrote tools' error output straight into
  `updates/result.log`, a file in a directory the service user owns, as root: a planted symlink there would have
  sent that output into any file on the box. Every line now goes through the root-only working copy and is
  renamed into place. Existing installs: rerun `./deploy/setup.sh 10-selfupdate`. The older standalone copy of
  the helper under `ops/` is gone; the deploy step is the one source.
- The bastion's listen-rights script names the grants-file format it reads (`rac-principals format 2`), and the
  server compares it with the format it writes at start and in the diagnostics (`bastion`), with a health alert
  when they differ: a server update that changes the format without the bastion step being rerun used to turn a
  device's file session away silently once listen rights were enforced.
- The grants file is world-readable whatever umask the service runs under; sshd reads it as `nobody`.
- A second VNC viewer joins a session started under a file lock instead of restarting the tunnel for a file
  port nobody has asked for yet.
- The server names MySqlConnector 2.6.2 itself rather than taking the 2.4.0 its EF Core provider asks for
  (GHSA-473q-m89c-ghf8: a password sent before the certificate is checked under `VerifyCA`/`VerifyFull` without
  `SslCa`). A local database, `deploy/`'s default, was not exposed, nor was a remote one under the default
  `SslMode`; a remote database with `VerifyCA`/`VerifyFull` and no `SslCa` was, and is covered by this update.
- The session's VNC password reaches the operator only once the device has let the request in. It used to come
  back with the open-tunnel result, before the person at the device had answered, so an operator they turned
  away still held the password of another operator's running session. It now rides on the access result and is
  handed over with a positive answer only.
- A file session brings up the file port alone. The agent used to forward the VNC port for every session, so a
  password saved from an earlier session could reach the screen behind someone's file session; the bastion is
  told the same (a file session is granted the file port only).
- The SSH key rotation's probe no longer asks for a throwaway reverse forward, which the bastion's listen rules
  would turn away; it authenticates and nothing more.
- The bastion's grant is written before the open-tunnel command is sent, not after its bookkeeping, so a device on
  a fast link does not reach the bastion ahead of its permission; a grant that cannot be written keeps the
  command queued.
- A device may bring a reverse tunnel up on the bastion only when an operator has just asked for it, and only on
  its own two ports. Every agent certificate carries the same principal, so any valid certificate (every
  enrolled machine's, that is anyone who is SYSTEM on one) could bind another device's reverse port: hold it so
  that device cannot be reached, or sit a fake endpoint on it for the next operator. The server now writes a
  grant the moment it delivers an open-tunnel command (device, VNC port, file port, time), and the bastion's sshd
  (an `AuthorizedPrincipalsCommand` installed by `deploy/steps/05-bastion.sh`) lets that device listen on those
  ports for two minutes; any other device, and every operator certificate, may not listen at all. A tunnel that
  drops is not rebuilt by the agent: the operator connects again, which grants again. Rolled out in observe mode
  first, then per device, then for all. Existing installs: rerun `./deploy/setup.sh 05-bastion`.
- The VNC password belongs to the session, not the device. It used to stand for as long as the agent kept it and
  went out to every console user in the device list, so an operator whose access had ended could still connect
  while someone else had the device's tunnel open. The server now chooses it at open-tunnel: the agent gets it
  in the signed command (signature version 3) and sets it on its VNC server before the tunnel comes up, the
  operator gets the same one with the access result once the device has let the request in, and the list no
  longer carries it for such a device. One
  password is kept for an hour from the time it was chosen, so a second operator joining or a reconnect within
  the hour reuses it without a VNC restart. An older agent keeps its standing password and the list still carries
  it for that device; an admin's "show password" shows whichever is current.
- A device's sign-in lock runs out after an hour. It used to hold until an administrator cleared it, and since
  the device id in a sign-in request is the caller's word, anyone who knew a device id could lock that device's
  console out for good with five bad passwords. The lock still slows a guess to five tries an hour, still shows in
  the list and still alerts; an administrator can still clear it early.
- The "allow unattended access" switch is gone from the group editor and the group list. The agent never
  evaluated it (only "consent required" decides), so it looked like a safeguard and was not one. The
  stored value is kept as it is.
- The agent accepts device-bound command signatures only. The original, unbound form (what agents older than
  2.2.7.1 understand) is still signed by the server for those agents, but a 3.1.0 agent refuses it: an unbound
  command could be replayed at a device it was never meant for. A device whose agent version the server does
  not know yet (a fresh install, a re-imaged machine) now gets the bound form straight away.
- Enrollment files are no longer trusted by their names. The data folder's clean-up used to keep
  `enrollment.json` and the key files whoever owned them, so a local user could plant an enrollment before the
  first install and point the SYSTEM service at a server and signing key of their choosing. `enroll` now hands
  its files to Administrators, and the clean-up removes enrollment files owned by anyone else, like any other
  foreign file.
- Locking file transfer at the device ends a running file session. The lock used to count only when a tunnel
  was opened; a session already running kept its token and went on as SYSTEM. The agent now watches the lock
  while the service is up (every five seconds) and on every request: switching it on forgets the session's
  tokens and cuts off a transfer in flight; an upload lands in a part file and replaces the destination only
  once complete, so a cut-off one leaves the destination as it was. A session does not survive a lock-and-unlock
  either, however brief: every lock leaves a stamp the service compares against.
- Every Windows component and the server are built on .NET 10.0.14 (the servicing updates through October);
  the 3.0.0 builds carried 10.0.11.
- The package store sweeps itself. Every upload added a record and a file and nothing ever removed them, so the
  store held every version ever uploaded. The server now keeps, per channel and component, the current package
  and the one before it, drops the older records and deletes the package files nothing points at; generated
  MSIs and anything else in the directory are left alone. Runs at start-up and after each upload.
- A name that is in the fleet twice is numbered. A machine re-imaged by Autopilot enrols as a new device (new
  identity, new key) under its old name, so the list showed the name twice with nothing to tell the records
  apart. The console now shows `1/2` after the older record and `2/2` after the newer one, ordered by enrolment
  (the server sends the enrolment time; the tooltip says when); a name sort keeps 1 before 2.
- The console reconnects after sleep. Its tunnel to the server kept accepting connections for a while after the
  laptop woke, with nothing alive behind them, so the first click (a device's properties, the list) failed with
  "an error occurred while sending the request" until ssh noticed. The console now drops the tunnel on resume
  and opens a fresh one for the next request, and a query that dies on the wire is sent once more through a
  fresh tunnel.
- The file manager sorts by any column: a click on *name*, *size* or *modified* orders the pane by it, a second
  click reverses it. Folders stay above files and `..` on top; the order survives navigation and a refresh.
- The agent waits a minute after an update command before it starts the download. The command tends to arrive
  the moment a device comes back from sleep or roams onto another network, when its link is at its flakiest, and
  a download of tens of megabytes started right then broke more often than not.
- A paused update is never final. When a package did not take effect after three attempts in six hours, the
  server used to stop offering it until the device reported something else or the server restarted; a download
  that broke on a laptop's sleepy link left that laptop behind for good. The pause now lasts six hours, then the
  device is tried again (and paused again if it still does not take). The note on the device says when.

## What's New in 3.0.0

**Every key a device holds now lives in its TPM.** The device's mTLS key and the tunnel's SSH key are named,
non-exportable CNG keys - in the
TPM where it is usable, in the software key storage provider otherwise - and no private key is written to a file
any more. Certificates renew themselves, a lost TPM key is recovered with one click, and a security review's
findings are fixed across the stack. Every component is **3.0.0.0**; one schema change for all of it,
`upgrade-3.0.0.sql` (idempotent).

**The device key lives in the TPM, and certificates renew themselves**
- A device's mTLS key is now a named, machine-scoped, non-exportable CNG key: in the TPM (Microsoft Platform
  Crypto Provider) when the machine has one that is ready and not flagged for vulnerable firmware, otherwise in
  the software key storage provider. The certificate sits in `LocalMachine\My` bound to the key; nothing private
  is written to a file any more. An administrator, or a lifted disk, no longer yields a usable device identity.
  Enrollment creates the key this way; the DPAPI-sealed PFX remains only for machines where CNG key storage is
  unavailable.
- Devices enrolled earlier move their key into the TPM by themselves: 5–30 minutes after the 3.0.0 agent starts
  (randomized, so a rollout does not re-key the whole fleet in one minute) it asks the server for a certificate
  for a new TPM key (`/api/rekey`, authenticated with the current certificate). The server issues it but keeps
  the current certificate primary until the device proves the new one with a call made with it
  (`/api/rekey/confirm`); only then does the agent switch, rewrite `enrollment.json` and delete the old key and
  file. A failure anywhere leaves the device on its old identity; the offer lapses after an hour. The retired
  certificate is accepted for ten more minutes, for connections already open. Both steps are audit rows.
- The same path renews a certificate within 180 days of its end, so the
  825-day certificates from 2026 renew in 2028 instead of expiring, and a device switched off for a whole
  summer break still has a valid certificate to renew with when it returns.
- Telemetry reports where the key is (`tpm` / `software` / `file`) and when the certificate expires; the server
  records the expiry at issue as well.
- The console's TPM row says where the key is (*kulcs: TPM / szoftver / fájl*, yellow when a ready TPM is not
  used yet) and when the certificate ends. *Commands → Új eszközkulcs (TPM)* makes a device re-key now, for
  example after a TPM firmware update; answered like a power action.
- **A device whose TPM lost its key** (a BIOS update that cleared the Intel PTT, a deliberate TPM clear) has no
  certificate to authenticate with. The agent notices, creates a new key and sends a lost-key request without a
  certificate (`/enroll/rekey`, rate-limited, one pending per device, seven days). Nothing is issued by itself:
  the device turns yellow in the console (*KULCSKÉRÉS*, with the name and address it reports and when), and
  *Approve* issues the certificate for the same device id - the old one is out at once - while a context-menu
  item rejects it. The device polls every minute and comes back with its id, group and notes. Every step is an
  audit row (`device-rekey-request`, `-approved`, `-rejected`).
- On Windows 10 the Platform Crypto Provider reports a machine key as not being one, which made the
  framework's certificate-to-key binding fail with "keyset does not exist" (the key was fine); the binding is now
  written by hand where the framework's fails, and every binding is proven by a test signature before it counts.
- A lost-key recovery deletes the previous key as well
  when it is still in the key store, and the server's lost-key log line names the device by its id.
- **The tunnel's SSH certificate is short-lived.** It lives three days (`Server:Bastion:AgentSshCertValidityDays`), and the agent fetches
  a new one over mTLS (`POST /api/ssh-cert`) - that is, only the device holding the TPM-bound client certificate
  gets one. A copy of the key file is worth nothing after three days, and a device switched off for months simply
  asks for a fresh certificate when it returns. The first time the new agent sees its 825-day certificate from
  enrollment it rotates the key instead: new key, new certificate, the previous key on the bastion's revocation
  list (audit row `device-ssh-key-rotated`), so copies made before this release stop working at once; a device
  re-key rotates the tunnel key too. Running tunnels are never touched. Enrollment keeps issuing the long
  certificate, because older agents never ask for another one.
- A device whose certificate has expired (switched off past its end) now takes the lost-key path by itself:
  a yellow request in the console, one click, and it is back.
- On a rotation the agent also names the key it used until now and proves it
  holds it (an OpenSSH signature with that key over the new key), and the server revokes it when its own record
  of the device has none (a few early enrollment rows had no key on record). Without a valid proof, or for a key
  any record lives on, nothing is revoked on the device's word.
- The tunnel certificate is checked the moment the command channel comes up, so after a server
  outage longer than the certificate's life the tunnel is back as soon as the server is, not at the next
  six-hourly check.
- A rotation that had nothing to revoke (no key on record) or whose previous key was already
  on the list says so in the log, instead of looking like a revocation.

**The tunnel key lives in the TPM too**
- The SSH key the agent opens its tunnels with is now a named, non-exportable CNG key like the device key: in
  the TPM where it is usable, in the software key storage provider otherwise. No private key file exists any
  longer; ssh.exe gets the public half from a file and the signatures from an ssh-agent built into the agent
  service (a named pipe only SYSTEM may open, named through SSH_AUTH_SOCK). P-256, which TPMs and OpenSSH
  agree on; the ed25519 file keys of older enrollments are replaced.
- Devices move over by themselves: the agent makes the new key beside the current one, the server issues a
  three-day certificate but keeps the current key on record, the agent opens a real connection to the bastion
  with the new key, and only after that confirmation does the server revoke the previous key and adopt the new
  one. A failure anywhere leaves the current key in use; a key the bastion refused is not tried again for a
  day. Agents before 3.0.0 keep the immediate switch. Running tunnels are never touched.
- New enrollments create the key in CNG from the start; a machine without CNG key storage keeps the key file.
- Telemetry reports where the tunnel key is, and the console's TPM row shows it (*alagút-kulcs: TPM / szoftver
  / fájl*), yellow on a ready TPM that does not hold it yet.
- Schema: `Devices.SshKeyProvider`, `PendingSshPublicKey`, `PendingSshUntil`.

**The rest of the release is about seeing**: what a device is doing when something is wrong, and what the
server is doing when nobody is looking. Verbose logging on demand, a file log on every agent, a server that
mails when its own checks fail, and the first automated tests - then a security review and its fixes.
`upgrade-3.0.0.sql` adds the six TPM telemetry columns, the six re-key columns, the three tunnel-key columns and
the `RekeyRequests` table.

**Verbose logging on demand**
- *Commands → Verbose log for 24 hours* (and *off*) in the device menu. The agent raises its live log level to
  Debug without a restart: the switch is a small file next to the enrollment (`diag.json`) that the agent watches,
  with the expiry inside it, so it reverts by itself when the time is up, a service restart included. Only the
  expiry is read from it; the log levels it switches to are fixed in the agent. TightVNC's own log turns detailed for the same period (its log level is part of the VNC hardening, so
  the watchdog applies it within half a minute, restarting tvnserver once) and goes back afterwards.
- The command is queued for an offline device like any other and answered with `diag-on` / `diag-off`; the audit
  log records who switched it and for how long. Its hours are a signed field that older agents do not know, so
  the server refuses the command for an older agent instead of letting it fail the signature check.

**A file log on every agent**
- The agent now writes a daily file under `C:\ProgramData\RemoteAgent\logs` (14 days kept), in the same format as
  the server's log, next to the Windows event log it always wrote. The event log stays at Information; only the
  file receives the Debug detail while verbose logging is on. An operator downloads it with the file transfer and
  reads it whole, instead of exporting an .evtx.
- TightVNC logs to a fixed place, `C:\ProgramData\TightVNC`, at level 2 (errors and warnings) normally; the agent
  rotates a file past 5 MB when it restarts the service, since TightVNC never rotates its own.
- A failure of the VNC self-heal used to be logged at Debug, which the event log never shows: a device whose VNC
  was broken for hours left no trace. It is a warning now, once per kind of failure, not every 30 seconds.

**The server mails when its own checks fail**
- Every 30 minutes the server evaluates the snapshot the console's Diagnostics tab shows: a disk under 10 % (or
  1 GB) free, a database that is unreachable or slow, the public TLS certificate failing or within 14 days of
  its end, a package file missing, an unusable log directory, a self-update that rolled back, device
  certificates within 60 days of their end, and devices that send telemetry while none holds a command channel
  (the symptom of a stuck 443 multiplexer). A check that starts failing is mailed to the support address at once,
  again every 24 hours while it keeps failing, and once more when it clears; every transition is also a line in
  the server log. `Server:Alerts` holds the thresholds and the switch.
- What the server cannot report is its own absence: an outside probe of `/health` is still the way to know that.

**Audit log retention**
- Audit rows are operator actions with their source addresses, and they lived forever. `Server:AuditRetentionDays`
  (365 by default, 0 keeps everything) bounds them; the sweep runs every six hours together with the device history.

**An update that never takes effect stops being re-sent**
- A device that installs a package without its reported version changing (one whose TightVNC service points at
  a stray copy of tvnserver, say) was sent the same update every ten minutes, forever: the hourly breaker
  needed eight attempts and the ten-minute wait allowed six. After three sends of the same package in six
  hours with the device still behind, the server stops and records on the device which update does not take
  and what the device reports instead. A device that keeps reporting the same thing gets no further sends,
  however long ago it was paused; when its report changes (the device was repaired, another package got in),
  one more attempt goes out. The pause is kept in memory on the server - a restart costs a stuck device one
  more attempt - and the note on the device survives telemetry passes that carry no incident of their own.
- A paused component no longer holds back the components after it: the agent update goes out even while the
  updater's package cannot be taken.
- An uploaded package is stored under a name that carries its own hash, so uploading a version again never
  overwrites the file a promoted channel's record still points at (devices then discarded every download of
  that package as a hash mismatch). Promote a channel's package again to refresh a record whose hash went stale.

**A sign-in lock that could be stepped around**
- A sign-in request naming a device id the server did not know - a console on a device that had been deleted, or a
  made-up one - was tracked by neither the device lock nor the source-address lock, so its failures were never
  counted. Such requests now count against the source address, like a keyless sign-in.

**Limits where anyone can knock**
- Password checks (Argon2id, 64 MiB each) run at most a few at a time, so a burst of sign-in attempts queues
  rather than exhausting the server's memory. When the queue is full the answer is `busy` (503). An unknown user
  name is checked against a dummy hash, so its answer takes as long as a wrong password. User names over 128
  characters are refused.
- Windows Hello challenges: a user keeps a few outstanding challenges, so another request in their name no longer
  replaces theirs. Signing in uses up only the challenge the signature matches, and the store has a ceiling.
- The agent command channel closes a connection that sends a message over 64 KB. An access result counts only
  from the device the command went to, and parked early answers have a ceiling.

**Accounts and passwords**
- Changing a password asks for the current one. A session on its own - a console left open, a token that leaked -
  can no longer take an account over by setting a new password. The forced change after a temporary password is
  exempt, since that password was typed moments earlier and older consoles do not send it along; this
  one does. After any change, the account's other sessions and its remembered devices are signed
  out; the console that made the change stays in. Both outcomes are in the audit log.
- An authenticator code is accepted once. The verifier tolerates a step of clock drift, which kept a code valid
  for up to 90 seconds; a code seen once could sign in again inside that window. The server now remembers the
  newest accepted step per user and refuses a second use.
- The first admin's temporary password no longer goes to the server log, which is kept for weeks and shipped
  elsewhere, but to `/var/lib/remoteserver/first-admin-password.txt` (`Server:FirstAdminPasswordPath`), readable
  by the service user only; the file is removed once that password has been changed. `09-blob.sh` prints it from
  there.
- *Connect* names the device's own tunnel port or none. A caller could pass any port, including another
  device's; the server now refuses a port that is not the device's.
- Two commands sent to one device at the same moment (two operators, or a command racing a close frame) each took
  the socket for themselves and one of them failed; sends to a device are now serialized.

**What the consoles keep on disk**
- The "remember this device" trust token is no longer in the clear in `config.json`: on Windows it is sealed with
  DPAPI to the signed-in Windows user, on Linux the config file and its folder are owner-only. A config written by
  an older console still loads, and the next save seals it.
- The Linux console's VNC password file is created owner-only from the first byte, in a folder of the operator's
  own, rather than written to `/tmp` and tightened a moment later.
- The Lite and Linux consoles start `ssh` and `ssh-keygen` by their full path (the system location first), not
  by a name the PATH resolves, so a same-named program in a user-writable folder cannot stand in for them.
- `racctl token` reads the token from standard input, typed without echo or piped, instead of taking it as an
  argument that lands in the shell history.

**What a local user on a shared device could reach**
- The consoles and the Helper check who serves the agent's named pipes before using them. A pipe name is first
  come, first served: while the agent was down, any signed-in user could have created `RemoteAgent.broker` and
  received the operator's sign-in through it. The other end must now run in session 0, which only a service
  does; anything else counts as no agent. The agent itself claims its pipe names as first instance and logs an
  error, retrying, when the name is already held.
- When a console's `ssh` forward dies under a session, the agent takes its loopback port over at once and holds
  it, answering nothing, until the session ends; before, the port was free and the console kept sending its
  session token to whoever bound it next.
- The file service binds its loopback port when the agent starts, not when a session first needs it, and forgets
  its session tokens when the tunnel closes.

**Commands bound to their device**
- A command's signature now covers every field and the device it was issued for (signature version 2): the
  file-session token and the tunnel's purpose used to ride unsigned, and a command signed for one device would
  have verified on another. The server signs version 2 for agents from this release and the original form for older
  ones; a new agent accepts both, so a mixed fleet keeps working.

**Only HTTPS**
- The agent does not connect to a plain-HTTP server off the local machine, and enrollment refuses such an
  address; the Lite and Linux consoles refuse it at sign-in. Plain HTTP to localhost stays for development.

**The console's file copy stays in the folder you chose**
- File names in a listing (a download's come from the device) are used only when each is one plain name. Names
  with `..`, a drive or path, a separator, a wildcard, a control character or a Windows device name (CON, NUL…)
  are skipped and counted. The joined path must also stay inside the destination folder. A folder copy stops
  below 64 levels, and the console asks before overwriting what is already in the destination.

**TPM telemetry**
- The agent reports the device's TPM from `tpmtool getdeviceinformation`: present, version, manufacturer id,
  ready for storage (keys can be created in it), ready for attestation, and whether Windows flags its firmware as
  vulnerable. It is read once and then every six hours. The console's device details show it on a TPM row:
  a warning for no TPM or one not ready for keys, an error for vulnerable firmware. The device key is meant to
  move into the TPM, and this shows beforehand which devices could hold it.
- Schema: six nullable `Devices` columns, part of `upgrade-3.0.0.sql`. NULL means unknown (an older agent),
  never "no TPM".

**The server believes nginx's identity headers only from nginx**
- New setting `Server:ProxySecret`. nginx sends it in `X-RAC-Proxy`, and the device identity
  (`X-Client-Verify`/`X-Client-Dn`) and real-address (`X-Real-IP`/`X-Forwarded-For`) headers count only on requests
  that carry it. Kestrel's loopback port is reachable through the bastion's forwards as well. Empty (the default),
  everything works as before. The installer (`deploy/steps/07-nginx.sh`) generates the secret and sets up both sides.
  On an existing server, configure nginx first, then the server.
- `?deviceId=` identifies a device only in Development, and telemetry without an identity is refused instead of
  being filed under an "unknown" device.
- Deleting a device revokes it. The command channel, the SSH-over-WebSocket bridge, telemetry and the VNC
  password report now accept only a device the server still knows, with a status other than rejected or revoked.
  A deleted device no longer re-creates itself from its next telemetry, and its open command channel is closed
  at once. When nginx passes `X-Client-Fingerprint` (`$ssl_client_fingerprint`), the certificate must also be the
  one the server last issued to that device. The installer sets this up; without it, the other checks still
  apply. Update downloads (`/api/updates`) are unchanged, so consoles of every version keep updating.
- At the bastion too: the deleted device's SSH key goes onto an OpenSSH revocation list (KRL), and every
  certificate issued for that key is refused from then on. Nothing has to expire, and devices that sit offline
  for months are not affected. The server keeps `/var/lib/remoteserver/ssh/revoked_keys.krl` up to date
  (`Server:Bastion:RevokedKeysPath`), creating it empty at start. `deploy/steps/05-bastion.sh` points the agent
  user's `Match` block at it (`RevokedKeys`), so an unreadable list could never lock out an administrator's login.
- nginx matches `/agent`, `/ssh`, `/api/` and `/admin/` regardless of letter case, and drops identity headers a
  client sends itself.
- The diagnostics (`/admin/server/diag`, `proxyTrust`) and a line at every start say whether the proxy secret is
  enforced and whether nginx's fingerprint header is arriving, so the state of the proxy trust is readable
  without a shell on the box.

**The agent's data folder belongs to SYSTEM and Administrators**
- `C:\ProgramData\RemoteAgent` (and TightVNC's log folder, `C:\ProgramData\TightVNC`) used to keep the permissions
  ProgramData hands down, which let every local user read the files and add new ones. The agent and the Helper now
  give both folders a protected ACL when they start - SYSTEM and Administrators only, `enrollment.json` stays readable
  for the console - and remove anything inside that neither of them created, links included.
- The Helper replaces only the RemoteAgent service's own executable (from its registry entry), and only from staged
  files SYSTEM or Administrators created; the agent does the same when it replaces the Helper. Update downloads are
  always written to a new file.
- The agent's ssh runs with `-F none`: the tunnel's options are all on its command line, and no `ssh_config` on the
  machine can add to them.

**Sleeping and roaming devices**
- An agent whose command channel dropped reset its reconnect delay only after a clean close, so a device roaming
  between networks sat silent for up to two minutes after each move. The delay now resets after any established
  connection, and a change of the device's addresses triggers a reconnect at once.
- The agent keeps the device awake for the duration of a remote session (a Windows power request) and releases
  it when the session ends, so a laptop no longer dozes off under the operator.
- *Connect when it wakes*: connecting to a sleeping device queues the connection, the console waits up to 30
  minutes and starts the session the moment the device reports in; withdrawing cancels the queued command. A second
  click while the first is queued no longer stacks a second tunnel.
- TightVNC is hidden from the device's users: no tray icon or control interface, no Start menu group or desktop
  shortcuts, and the logon entry that brought the tray icon back is removed. Only processes running as the
  signed-in user are ended; TightVNC's own screen-reading helper, which the service starts in the user's session
  under its own account, is left alone.
- Server-side, queued commands gained a cancel endpoint, and a queued connection is attributed to the operator who
  asked for it.

**Deployment hardening**
- The database role the server runs with gets `SELECT, INSERT, UPDATE, DELETE` only; the schema load and a restore
  go through the root socket, as the update helper already did. Existing installations keep their role until the
  grants are changed by hand (see *Upgrading*).
- The nginx template sends HSTS; `deploy/backup.sh --encrypt` seals the fleet-identity archive with a passphrase
  (`restore.sh` recognises it); the CI token is read-only except for the release job; the deployment scripts are
  pinned to LF so a Windows checkout cannot break them on the box.
- `deploy/KEYS.md` lists every key and certificate the server and the devices hold, what each protects, how it is
  rotated - and that device certificates expire 825 days after enrolment with no renewal yet, which the alerts
  now warn about 60 days ahead.
- The root helpers (self-update, rollback, console backup) work in directories the service user owns, and used
  to write, chown and shred through whatever was there - a symlink planted by a compromised service would have
  handed it any root file. They now refuse symlinks, touch only their fixed file names, validate the backup
  name they read, unpack the staged package without its owners, modes or device nodes, and run the staged SQL
  in the MariaDB client's sandbox mode (10.11.7+), where a `\!` line cannot start a shell. The binaries under
  `/opt/remoteserver` and the secrets under `/etc/remoteserver` belong to root now, readable by the service and
  never writable by it, and the unit gets `ProtectSystem=strict` (writes only under `/var/lib/remoteserver`),
  `PrivateDevices` and friends.
- `setup.sh` no longer unpacks whatever sits at `/tmp/remoteserver.tar.gz`: a local package is copied into a
  private directory first, a downloaded one is checked against the release's `SHA256SUMS`, and `schema.sql` is
  fetched at the release's tag rather than from `master`. `RAC_GH_RELEASE` pins a release.
- Backups: `backup.sh` works under `umask 077` from the start; the passphrase-encrypted archives use 600 000
  PBKDF2 iterations (restore still opens older ones), and `restore.sh` no longer puts the passphrase on
  openssl's command line.
- CI publishes `SHA256SUMS` over every release asset; Dependabot watches the test project's packages too.

**First automated tests**
- `tests/RemoteAppClient.Tests` (xUnit, 201 tests by the release) covers the command signature's canonical forms, the liveness
  decision, the clock-skew tracker, the access-result store, the token gate, the log store, the password hasher,
  the secret protector, the verbose-logging switch and file log, the SSH certificate and key encodings (the
  proof of possession verified against a real ssh-keygen), the re-key policy, the package file naming, and that
  every localized string exists in both languages with matching placeholders. CI runs them on every push, and a release waits for them.

**Upgrading**
- Server first: upload `RemoteServer-linux-x64.tar.gz` with `upgrade-3.0.0.sql` and *Update server* (or
  apply the SQL by hand; it is idempotent). Set *Support e-mail* in *Server settings* if it is empty, or the
  alerts go to the log only.
- Then the agents (3.0.0.0): each device re-keys into its TPM by itself 5–30 minutes after start, and moves
  its tunnel key into the TPM by a proven rotation; the first
  watchdog tick restarts tvnserver once, for the new log settings; command signatures become device-bound
  (version 2), older agents keep the original form. The console needs 3.0.0 for the key rows, lost-key approval
  and the verbose-log menu, and it sends the current password with a password change; the updater, Lite and the
  Linux console carry the aligned version and the pipe check.
- Existing installations: `./deploy/setup.sh 10-selfupdate 12-backup` rewrites the root helpers and their units
  (nothing else). The ownership and unit changes are by hand: `chown -R root:remotesrv /opt/remoteserver
  /etc/remoteserver; chmod -R u=rwX,g=rX,o= /opt/remoteserver; chmod 750 /etc/remoteserver; chmod 640
  /etc/remoteserver/*`, then in `remoteserver.service` replace `ProtectSystem=full` with `ProtectSystem=strict`
  plus `ReadWritePaths=/var/lib/remoteserver` and `PrivateDevices=true`, `daemon-reload`, restart.
- Existing installations, by hand on the box: narrow the database role
  (`REVOKE ALL PRIVILEGES ON remoteserver.* FROM 'remoteserver'@'localhost'; GRANT SELECT, INSERT, UPDATE, DELETE ON
  remoteserver.* TO 'remoteserver'@'localhost'; FLUSH PRIVILEGES;`) and add
  `add_header Strict-Transport-Security "max-age=31536000; includeSubDomains" always;` to the nginx server block.
  The deployment scripts only shape new installations.

## What's New in 2.2.5

Fixes from a week of running the fleet: two timing bugs that made a healthy device look slow or silent, a false
clock alarm on sleeping laptops, and a small console convenience. Every component is **2.2.5.0**. There is **no
schema change**. The release also covers 2.2.3 and 2.2.4, which ran on the maintainer's fleet but were never tagged.

**Tunnels no longer wait out ssh's ConnectTimeout**
- Both the device's reverse tunnel and the operator's local forward passed `ConnectTimeout=8` to `ssh.exe`, so that a
  dead bastion port would fail fast. The OpenSSH 8.1 client that Windows 10 (and Server 2016/2019) ships sleeps
  through the whole timeout before it notices that the connection is up: on a Windows 10 workstation the connect
  phase took 8.0 s with the option and was immediate without it, on a link where a plain TCP connect takes 1 ms.
  Windows 11's newer client does not have the bug, which is why only some devices were slow.
- The option is gone. The reverse tunnel's 12-second authentication deadline and the local forward's 15-second
  port deadline bound a black-holed port instead, and a forward that is still not accepting at its deadline is
  given up so the next transport (WSS) gets its turn, where it used to be assumed ready.

**A device that answers fast is no longer "not answering"**
- The open-tunnel, message and power endpoints bound the requesting operator to the command's nonce only after the
  command had been delivered and its status saved. An agent that answered before that bookkeeping finished (a
  desktop on a fast link does so routinely) had its answer parked under a placeholder, which the binding then
  overwrote. The console polled the empty result for 17 seconds and reported "the device did not answer" while the
  tunnel was in fact open, and the audit row for the connect said "?" with no device.
- The binding now merges into the parked answer instead of replacing it, and the audit row is written by whichever
  side learns the full context last, so it always names the operator and the device.

**A tunnel start is safe from the idle watchdog, and says where its seconds go**
- The idle watchdog took a tunnel whose ssh had just been started for a running one, and with the activity stamp
  still at the previous session's end it closed it mid-start. The start then failed with `No process is associated
  with this object` until somebody restarted the agent's services. The stamp is now set before the start, and a
  process disposed by another task counts as gone rather than as a fault.
- The agent times a tunnel start from ssh's own `-v` milestones (launch, name resolution, connect, key exchange and
  authentication) and logs the breakdown as a warning when it took 3 seconds or more, so a device's event log says
  which phase to look at. The agent also no longer compares its clock to the server's from a reply that a sleep
  interrupted (a round trip over 10 seconds is not read).
- The console's status line after a connect shows two numbers: how long the device took to answer the command, and
  how long its tunnel plus VNC took after that. A slow second number points at the device, not at the network.

**A sleeping laptop is not a clock error**
- Telemetry carries the time it was collected, and the server compared that with its own clock to spot devices
  whose clock has drifted (past 60 seconds the agent discards every command). A laptop that dozed off between
  collecting a report and the request reaching the server delivered an old stamp when it woke, which looks exactly
  like a clock that is behind: laptops on Modern Standby got *clock 34 s behind* on every lid-close and stayed
  marked *Error* until they stayed awake long enough to report again.
- Delay can only make a stamp look older, never newer, so the server now reads a device's clock from the freshest
  stamp among its reports of the last five minutes. A clock that is ahead is flagged from one report, since no delay
  can fake that; a clock that is behind needs two reports that agree. *Problem since* restarts only when the kind of
  problem changes, not when the offset jitters by a second.

**Click a telemetry value to copy it**
- On the device's Telemetry tab and in the session side panel, clicking a value (hostname, addresses, make and
  model, serial number, device id, anything) copies it to the clipboard, with a short confirmation in place. Only
  the value text is the target, so a click that merely brings the window forward does not replace what was on the
  clipboard; a placeholder value is not copyable.
- The panel now refreshes in place instead of rebuilding its rows every 30 seconds, and the public IP and its
  reverse name are separate rows (in the Linux console too), so a click copies exactly what the row shows and a
  narrow panel no longer truncates the address behind a long hostname.

**Versions**
- Every component carries 2.2.5.0. The updater and the CLI carry the aligned version only.

## What's New in 2.2.2

Hardening that came out of a real fleet move: a server restored onto a new box, and a batch of new devices enrolling
over poor mobile links. Every component is **2.2.2.0**. There is **no schema change**. The release also covers
2.2.1, which was merged but never tagged.

**MSIs keep one ProductCode**
- The generated MSI declared `Product Id="*"`, so every build got a fresh ProductCode. Deployment tools (Intune, GPO,
  SCCM) detect an installation by its ProductCode: a rebuilt MSI looked like a different product, was pushed onto
  machines that already ran the agent, and the shared UpgradeCode turned that into a major upgrade, which uninstalls
  and re-enrolls the device.
- The ProductCode is now constant (`Server:MsiProductCode` overrides it for an estate that already deployed another
  code; an invalid value falls back to the default). The UpgradeCode is unchanged and wixl still mints a new
  PackageCode per build. Running a rebuilt MSI on a machine that already has the product is refused by Windows
  Installer (1638), which is the point: the MSI is the first installer, versions ship through the release channels.
- In Intune, set *Ignore app version* to *Yes* for the app, because the agent updates itself and its version moves on
  without the MSI.

**No silently smaller MSIs**
- The package directory is deliberately not part of the fleet backup (large, re-uploadable), so after a restore the
  package rows exist and the files may not. The MSI endpoint treated a missing updater, client or TightVNC file as
  "leave it out": it built an MSI without TightVNC, logged nothing, and the devices installed from it looked healthy
  and had no VNC password.
- A current package whose file is gone now refuses the build with `<component>_file_missing` plus the file name and
  logs a warning. Building without TightVNC because the channel has no vnc package at all stays possible, is logged,
  and the response carries `includesVnc`. The console's MSI panel names the file to upload again instead of showing
  a bare 404, and says so when an MSI was built without TightVNC.
- The diagnostics snapshot has a `packages` entry (current packages, missing files); the same check runs once at
  startup and logs a warning per missing file. `restore.sh --db` ends with a reminder to upload the agent, updater,
  client **and vnc** packages again.

**VNC provisions itself when TightVNC arrives**
- First-time VNC provisioning (per-device password, hardening, report to the server) ran once, at agent start. A
  device installed without TightVNC stayed without a VNC password even after a `vnc` rollout had installed it, until
  somebody restarted the service. On a flaky mobile link that means catching the device online twice.
- The 30-second watchdog now retries whenever there is no password yet and TightVNC is installed or the bundled MSI
  is present. A real failure (msiexec, registry) backs off, doubling up to half an hour; "waiting for a vnc rollout"
  is logged once.

**racctl**
- `diag` and `status` print the server's JSON verbatim instead of round-tripping it through racctl's own types, so a
  newer server's fields are never dropped by an older racctl.
- `get /admin/...` works from Git Bash, which rewrites a leading `/` into a Windows path.
- `devices` shows the TightVNC version and the reconnect count of the last hour.

**Also**
- The remaining unordered single-row settings queries are ordered; EF Core's *First without OrderBy* warning is gone.

**Upgrading**
- Server: upload `RemoteServer-linux-x64.tar.gz` and *Update server*. No SQL. Afterwards take a snapshot and check
  that `packages` lists nothing as missing, especially on a server that was restored from a backup.
- Agent: roll it out to get the VNC self-heal. Console: needed for the new MSI messages. Updater, Lite and the Linux
  console carry the aligned version only.
- Rebuild your MSIs after the server update so they carry the fixed ProductCode, and re-point deployment-tool
  detection rules at it once.

## What's New in 2.2.0

A release about **seeing and running the server without a shell on the box**. Every component is **2.2.0.0**.
There is a **schema change**: `upgrade-2.2.0-api-tokens.sql` adds one table and is idempotent.

**The server's own log, readable from the console**
- The server writes a daily-rolling log file next to its other state (`/var/lib/remoteserver/logs`, 14 days;
  `Server:LogDir` and `Server:LogRetentionDays` change that) and serves it over the admin session. *Server settings
  → Diagnostics* shows the newest records with level, time-window and text filters, with Copy and Save as. Until now
  the log lived only in journald, which the service user cannot read: on a box where nobody has root, nobody could
  read it.
- If the directory cannot be created, the server keeps the newest records in memory and says so in the snapshot.

**A health snapshot**
- One click, or `racctl diag`: version, uptime, memory and load, disks, database latency and table sizes, fleet
  counts (devices, connected, reporting, flaky, pending commands), the log's state, what the public name resolves
  to compared with the box's own addresses, the certificate the public 443 actually serves and its expiry, and the
  self-update state. Both mistakes of the last server move would have shown up in it within a minute.

**Access tokens for tooling**
- An admin mints tokens for their own account (*Diagnostics → Access tokens*). A token is shown once and only its
  hash is stored; it needs neither the password nor 2FA, and everything done with it is attributed to the admin,
  with the token's name in the audit detail. Revoke it any time; revoking a user's sessions revokes their tokens too.
- Two scopes. **Read-only**, the default, opens the log, the snapshot and the fleet listings and never a secret: a
  token never receives VNC passwords or device notes, and cannot reach the backup, MSIs, enrollment tokens or user
  management. **Read + server update** adds exactly the three self-update routes (stage, apply, roll back) and is
  deliberately loud in the UI, because a package the helper installs *is* the server.
- A token is accepted only on the tunnel-only `/admin` path: without an enrolled device's SSH access a leaked token
  reaches nothing. Ten rejected tokens from one address block token authentication for ten minutes.

**racctl, a command-line client**
- `src/RemoteClient.Cli` builds `racctl.exe`: `logs`, `diag`, `status`, `devices`, `events`, `audit`, `get`, and with
  an update token `update <tar.gz> [--sql upgrade.sql]`, `apply` and `rollback`, the same steps as the console's
  *Server update* tab, waiting for the helper's verdict. It reaches the server through the local agent's broker like
  the console does, so it works on an enrolled Windows device with the agent running, and keeps its token
  DPAPI-protected. It is not a release artifact: build it where you use it.

**A server stop takes a second, not thirty**
- Every server stop used to take the host's full 30-second shutdown timeout: the agents' command-channel sockets are
  long-lived requests that stay open, and the host waits for open requests. On stopping, the server now sends every
  agent a close frame and aborts whoever has not answered within three seconds. Measured with 11 connected agents,
  a self-update went from 37 s to 8 s, and because a clean close resets the agents' reconnect backoff, all of them
  were back within two seconds of the new server listening; they used to trickle back over one to two minutes.

**Also**
- The single-row settings query no longer trips EF Core's *First without OrderBy* warning.

**Upgrading**
- Server: upload `RemoteServer-linux-x64.tar.gz`, then `upgrade-2.2.0-api-tokens.sql` (the tar first: uploading a
  tar clears a previously staged SQL), then *Update server*.
- Console: 2.2.0 is needed for the Diagnostics tab and token management; older consoles keep working.
- Agent, updater, Lite and the Linux console: no functional change, the version is aligned.

## What's New in 2.1.8

A release about **how RemoteAppClient itself is built and shipped**: the Windows executables are **code-signed**, a
server installed with `setup.sh` identifies its devices again, and one script covers every build. There is **no
database schema change**. Component versions: server and Windows console **2.1.7.0**, everything else **2.1.6.0**.

**Signed releases**
- The Windows assets of a release — agent, updater, console and Lite — are signed with an **Open Source Developer
  code-signing certificate** and timestamped, so the signature stays valid after the certificate expires. Windows
  can now verify who published them: Smart App Control accepts a valid signature, and SmartScreen reputation builds
  up on the certificate instead of starting from zero with every new file.
- The key lives in the cloud and signing needs the maintainer present, so CI still builds unsigned. `build.ps1 -Tag`
  rebuilds the tagged commit, signs it, and prints the command that replaces the release's unsigned exes.

**A fresh server that tells its devices apart**
- The server identifies a device by its client certificate, whose name nginx forwards as `X-Client-Dn`.
  `deploy/steps/07-nginx.sh` set that header for the command channel but **not for `/api/`**, so a server installed
  with `setup.sh` filed the telemetry of every device under a single device called `unknown`, answered VNC password
  reports with 401, and showed every real machine as *reporting only*. Hand-built configurations were not affected;
  it surfaced when a server was restored onto a new machine.
- On an existing server installed with `setup.sh`: add `proxy_set_header X-Client-Dn $ssl_client_s_dn;` to the
  `location /api/` block of the site configuration, reload nginx, then delete the device whose Telemetry tab shows
  deviceId `unknown`. Devices sort themselves out within a minute.

**One build script for every job**
- `.\build.ps1` without parameters now explains itself: `-Fleet` (signed with the fleet certificate, optionally
  `-Deploy`), `-Tag` (release build, signed with the release certificate, never deployed), `-Msi` (signs the MSI the
  server generated), `-ServerOnly` (the Linux server package) and `-Unsigned` (development).
- **The server package can be built on Windows**: `RemoteServer-linux-x64.tar.gz`, ready for the console's *Server
  update* tab. It is packed with explicit Unix file modes — only the apphost and `createdump` are executable — because
  a mode guessed by a Windows tool only fails once it reaches the Linux box.
- Signing scripts and folders are machine-specific and live in `build.local.psd1` next to the script, which git
  ignores: the public script carries no accounts, certificates or paths.
- A build no longer stops this machine's agent services unless it is really about to overwrite them (`-Deploy`).

**Also**
- The server logs executed SQL at Debug instead of Information; the journal had become mostly SQL text.

---

## What's New in 2.1.7

A release for **cleaning up a fleet**: notes for hundreds of machines at once, and a badge that stops calling a
switched-off machine flaky. There is **no database schema change**. Component versions are not aligned this time:
the Windows console is **2.1.7.0**, everything else is **2.1.6.0**.

**Notes for hundreds of devices at once**
- **Import notes** (admin-only, the new button next to *Refresh*): open or paste a `hostname;note` list — a sheet
  saved from Excel as CSV, or two columns copied straight out of it — and see line by line what would happen before
  anything is written: *New*, *Overwrite*, *Not found*, *Invalid line*, *Repeated*, *Empty note*, *Unchanged*.
- It writes **only to devices already enrolled**. An unknown name is reported and skipped, never created, so the same
  list can be run again as more machines arrive — and *Copy unknown names* hands you exactly the ones still missing.
- **A name shared by several devices goes to the one seen most recently.** The others are usually stale
  re-enrollments, and leaving them without a note is precisely what makes them easy to find and delete.
- Nothing is lost by accident: a blank note never clears one, and **overwriting an existing note stays off** until
  you switch it on — the preview shows the current note next to the new one.
- Excel is taken as it comes: the Windows code page its plain CSV is written in (as well as UTF-8 and UTF-16), quoted
  cells, the trailing empty columns of a sheet that once had more, a header row, fully qualified names.
- The console sends **device IDs, not names**, so the server writes exactly the rows you approved. Every changed note
  gets its own audit entry (*Note imported*, filterable in the log); the note text itself stays out of the log, since
  notes are stored encrypted.

**Offline means offline**
- A machine switched off at the end of the day could still show as **flaky** half an hour later. Flaky means three or
  more reconnects within the last hour, and it was checked before offline — so a device that reconnected a few times
  on its way out kept the badge for the whole hour. Now a device that has **stopped reporting is offline**, whatever
  its link did before; *flaky* is kept for a machine that is still sending data over a bad connection. The server
  (which writes the device history) and the consoles decide it the same way, and the status column now sorts by it.

**Also**
- Long lists — audit log, users, groups, device history — no longer grow a stray horizontal scrollbar that hid the
  last row once the rows overflowed.
- `build.ps1 -SignScript <script>` signs every exe **before** it is hashed or deployed. Agents verify an update's
  hash, so signing afterwards would make every agent refuse it. Accounts and certificates stay in your own script,
  out of the repository, and a failed signature counts as a failed build.

---

## What's New in 2.1.5

A release about **saying what is wrong**. A device could be online, green and reporting every minute while
silently discarding every command sent to it — and nothing, anywhere, said so. That happened on a live
machine and cost an afternoon to find; this release makes the fleet admit it in under a minute, and then
fix itself. This release **changes the database schema**: two nullable columns are added to `Devices`. Prod
applies the idempotent `upgrade-2.1.5-device-problem.sql`; a fresh install gets them from `schema.sql`.

**A device that admits what is broken**
- New **error** state, with the reason: the console shows a red badge and the concrete fault rather than a
  reassuring green one. The first fault it knows is **clock skew**, because that is what bit us — an agent
  refuses any command whose timestamp is more than 60s from its own clock, so a machine running 88 seconds
  fast is completely unreachable while looking perfectly healthy.
- **The server detects it on its own, with no agent update.** It compares the telemetry's own
  `CollectedAtUtc` against arrival. Telemetry is not signed, so it still arrives from a device whose every
  command is being thrown away — which makes it the only channel that can report that fault at all. The
  warning fires at 30s, half the window, while there is still time to fix it.
- The problem is stored as a language-neutral code and rendered by each console in its own language; an
  unrecognised code is shown raw rather than hidden, so an older console cannot swallow a fault it has not
  learnt the name of yet. State changes land in the device history like any other.

**An agent that fixes its own clock**
- Time sync runs at startup, periodically, and — the part that matters — **whenever the clock is shown to be
  wrong**. Two independent signals trigger it: a command that carries a valid server signature but an
  out-of-window timestamp (proof the fault is ours, not a forgery), and the `Date` header on every telemetry
  response, which catches it within one 60-second cycle without any command needing to arrive.
- The clock is never taken from either signal — they only prompt the agent to consult a real time source.
  A domain-joined machine is left alone (its time comes from the DC), and an existing NTP configuration is
  never overwritten; only a machine with no source at all is given one.
- The correction is measured and logged: *"the clock was stepped by −180s"*. A system that quietly moves a
  machine's clock by three minutes should leave a record that it did.

**Fewer confident wrong answers**
- The console no longer puts up **"waiting for the user at the device to approve"** when no one was asked.
  It could not tell before: it only knows the device's own tri-state consent setting, while the effective
  value comes from group inheritance — so the server now returns it. When consent really was requested the
  wait is unchanged; when it was not, a silent device is reported as a silent device.
- **Show VNC password** (admin-only, right-click): the console hands the secret straight to the viewer and
  never displays it, so reading one previously meant decrypting the database by hand. Every read is written
  to the audit log — that record is the point, which is why it re-fetches rather than using the copy already
  in the device list.
- "nem vezérelhető" is now **"csak jelent"**, which fits the badge.
- `build.ps1 -Deploy` replaces the live install in one step: stops the services, kills the console, swaps the
  binaries while everything is down, verifies each copy by hash, and only then restarts.

---

## What's New in 2.1.0

An **honesty** release: the console stops asserting things it cannot know. `Online` now means a device is
genuinely reachable, a machine that only *looks* dead gets labelled instead of buried, and — for the first
time — you can ask a device where it has been. This release **changes the database schema**: the per-minute
telemetry snapshot is replaced by an event log. Prod applies the idempotent
`upgrade-2.1.0-device-events.sql` through the in-app server update; a fresh install gets the table from
`schema.sql`.

**Online that means online**
- The badge could stay lit for hours after a machine fell off the network. The server's WebSocket had a
  keepalive *interval* but no *timeout*, so a socket whose peer had vanished was never torn down — the
  connection registry kept a dead handle and reported it as connected. One device sat "Online" with a
  four-hour-old last report while six commands were "delivered" into that dead socket. Sockets now time out
  (`KeepAliveTimeout`), and the badge additionally cross-checks the last report, so a lingering handle
  cannot outlive the truth.
- Because of that, starting a session against an unreachable device raised a **consent prompt nobody could
  answer**. Commands now report whether they actually reached the device, and say so plainly when they did not.
- New state **"nem vezérelhető"** — telemetry is arriving but the command channel is not up. This used to
  render as plain *offline*, which is why a demonstrably alive machine could show up as dead. Liveness is
  now defined in exactly one place, so the badge, the filters and the history cannot drift apart.
- **Both consoles now answer the same question the same way.** The state decision moved into shared code, so
  the Windows list badge, the Windows detail panel and the Linux console can no longer disagree about one
  device — they used to: the detail panel still said *offline* while the badge next to it said *nem
  vezérelhető*, and the Linux console, which knew only online/offline, said *offline* for both. Failing to
  connect now names the actual state instead of claiming the machine is offline.
- **The agent's command loop can no longer die quietly.** An unhandled exception ended the background
  service for good: the device kept sending telemetry — so it looked perfectly healthy — but never accepted
  another command until someone restarted the service by hand. The loop now catches itself and retries
  every 60 s.

**A fleet with a past**
- A new **Előzmények** tab (also on the right-click menu): when a device changed state (online / ingadozó /
  nem vezérelhető / offline), and when its IP moved. The reverse DNS is resolved and stored **at write
  time** — once a device has moved on, nothing can recover the name a past address used to have.
- The old `DeviceTelemetry` table wrote every device's full payload once a minute. It reached **755 MB
  across fifteen devices** in three months, and no endpoint and no client had ever read a single row of it —
  every current value already lives denormalised on the device row. It is replaced by `DeviceEvents`, which
  records only transitions and is pruned at **90 days**; a device that stays put and stays online now writes
  nothing at all. The database went from **811 MB to 4 MB**.
- **Deleting a device no longer times out.** One machine had accumulated 63,574 snapshot rows — enough to
  push the cascade past the request limit. The event log removes the cause, and the delete clears it too.

**Smaller things**
- **Hozzáférési napló**: the log tab and its context-menu entry now say what they actually show.
- The public IP is shown with its reverse DNS beside it, in the list and in the history.
- Console broker reconnects are serialized, and a port forward always resolves the *current* broker rather
  than one disposed mid-reconnect.
- The **Linux operator console is fully localized** — its device list, status messages and settings panel used
  to stay English while the rest of the UI switched language. Two long-standing slips went with it: an uptime
  under an hour printed a hardcoded Hungarian word on the English UI, and the console was missing the link-
  quality row the Windows panel has.
- Dependency bumps (NuGet + Actions); the **Avalonia family is aligned at 12.1.2** across the Linux console.

---

## What's New in 2.0.0

A **survivability** release: the fleet now rides out the things that used to need a human — a network
blip, a lost report, an expired session — and, for the first time, an **OS swap under the server**.
**No database schema change since 1.9.0.**

**Surviving the server's own OS**
- `deploy/backup.sh` + `deploy/restore.sh` capture and re-adopt the **fleet's identity**: the CA that
  issued every client certificate, the command-signing key, the bastion SSH host key each agent pins, and
  the database. Devices are never "imported" — their identity lives on the device; restore these and an OS
  swap is invisible to all of them. Miss the SSH host key and every tunnel breaks: `04-server` rebuilds
  `bastion.env` from whatever key is present, so the restore goes **first**, and the installer (which only
  generates secrets that are *missing*) then adopts the fleet instead of locking it out.
- The same backup from the console: **Server settings → Backup**. A root helper does the privileged part
  (the server cannot read the host key), and the archive is **always passphrase-encrypted** — it leaves
  the box through an 8-hour admin session, and the keys inside cannot be revoked. The server keeps no copy
  of the passphrase and drops the archive as it hands it over.

**VNC that comes back on its own**
- **A network blip no longer kills VNC for ~6 minutes.** The bastion released a dropped session's reverse
  port only after a 120s×3 keepalive, while the agent gave up in 45s — so a returning agent could not
  rebind its own (deterministic) port and `ExitOnForwardFailure` killed the tunnel. The bastion now
  mirrors the agent (15×3), the agent **retries** across the window, and the console **waits for the RFB
  greeting** instead of launching a viewer at a tunnel that isn't there.
- The **VNC-secret report retries until the server confirms it**. A lost one-shot report used to leave a
  device with no server-side password until someone restarted the agent — the failure mode of fresh
  installs on mobile / CG-NAT links.

**Fewer dead ends**
- **Restart RACD** (Devices → Commands): restarts VNC → Helper → agent, in that order, and **verifies the
  Helper is alive before the agent goes down** — it is the only thing that can revive a stopped agent.
- An **expired session** now says so and returns to sign-in, instead of surfacing a raw `401`.
- Dependency bumps (NuGet + Actions, Avalonia 12.1) and a warning-free Linux console build.

---

## What's New in 1.9.0

A **client redesign and power-telemetry** release. This is the first release to **change the database schema
since 1.8.0**: four nullable power columns are added to `Devices`. Prod applies the idempotent
`upgrade-1.8.9-power.sql` (`ADD COLUMN IF NOT EXISTS`) through the in-app server update; a fresh install gets
the columns from `schema.sql`.

**Operator console redesign**
- A token-based visual overhaul of the Windows client: a compact, Hungarian-localized sidebar, tighter device
  stat cards, an icon-only refresh on the Devices page, and a polished deep-dark login screen.
- Bundled **IBM Plex** UI fonts (OFL), embedded in the single-file exe so they load without a system install.
- **Dark, click-to-sort list headers** throughout — the Devices list and the Channels/MSI device list sort on
  any column (version-aware), and the old white native ListView header is gone in dark mode.
- The Devices page **auto-refreshes** every 10 s, so "last seen" and online state stay live.

**Power telemetry (battery & sleep)**
- The agent reports **battery charge %**, **charger (AC) state**, and the configured **sleep timeout** on mains
  and on battery. Charger state is **event-driven** (a `GUID_ACDC_POWER_SOURCE` notification), so plugging or
  unplugging shows up on the next telemetry beat instead of waiting on a stale Session-0 poll.
- Opening a VNC session to a machine that may drop off now raises a **sleep warning** — on battery, or on mains
  with sleep still enabled — with the idle-to-sleep time. The telemetry panel gains **Akku/táp** and **Alvó mód**
  rows.

**Quality of life**
- Device notes accept **multi-line input** (Enter inserts a newline); one-line list and header previews collapse
  the newlines to spaces so wrapped notes no longer smear together.
- Dependency bumps (NuGet + GitHub Actions) via Dependabot.

**Compatibility** — the new power columns are nullable and the new telemetry fields are additive, so a 1.9.0
server stays compatible with older agents (they simply report no power data) and the 1.9.0 client renders older
devices with the power rows blank.

---

## What's New in 1.8.5

A fleet **reliability and observability** release. **No database schema change since 1.8.0.**

**Agent liveness over a named pipe**
- The Helper (updater) now reads agent liveness from the agent's read-only status pipe
  (`RemoteAgent.status` → `LastHeartbeatUtc`) instead of a heartbeat file, removing a file-race that could
  report a bogus multi-billion-second "stale heartbeat" and force an unnecessary agent restart.
- A two-poll confirmation keeps a single transient blip from restarting a healthy agent. The legacy
  heartbeat file is still written for an older, file-based Helper during a rolling update and **self-retires**
  once the co-located Helper is the new pipe-aware build.

**Flaky-link detection (observability only)**
- The device list now tells **"alive but on a poor network"** apart from **"offline / dead"**: a device with
  frequent C2 reconnects shows as **`◐ flaky`** (amber) instead of **`○ offline`** (grey), with the reconnect
  count in the tooltip and a *Link* row in the telemetry panel.
- Computed **server-side** from C2 connection churn (in-memory, last hour). It is **pure observability and
  never triggers a restart**, needs no schema change, and is backward/forward compatible (older clients
  ignore the new field; an older server leaves it dormant).

---

## What's New in 1.8.0

1.8.0 adds **agentless operator consoles for Linux and Windows** and hardens the keyless sign-in path.
Highlights since 1.7.0:

**Operator consoles for Linux & Windows (new)**
- Two viewer-only consoles — **"Multiserver Linux RemoteAppClient Lite"** (Avalonia; `.deb` + AppImage) and a
  **Windows Lite** (WinForms; portable single-file `.exe`). Both show only **Devices, Settings, and About** —
  no admin features, even for admin accounts.
- **Server-independent / multi-server**: you type the server at sign-in; nothing is installed on the operator's
  machine and no agent is required there.
- **Agentless transport**: on sign-in the server mints a **short-lived operator SSH certificate** (gated by the
  per-account *keyless-operator* flag) and the console opens its own bastion tunnel — no local SYSTEM agent.
  This deliberately relaxes the Windows-SYSTEM rule for the separate Lite build only; the full client is unchanged.
- The Linux console is fully **localized (hu/en) with a language switch**, and both consoles show a
  **GitHub-release update notice** (portable clients have no self-update).

**Security**
- The **keyless-operator flag** (per account, set from the Windows console: Users → user → *Keyless operator*)
  gates the new consoles; off by default.
- **8-hour operator session + certificate** (one work day), aligned and auto-expiring.
- **Keyless brute-force protection**: failed sign-ins and password-recovery from a keyless source are
  rate-limited **by source IP** — a synthetic, auto-expiring lock that **never locks the user account** — with
  the **real client IP** recorded in the audit (operator-cert mints and failures show who, when, and from where).
- **Dependabot** (dependency updates) and **CodeQL** (code scanning) run in CI.

**Under the hood**
- Shared **`RemoteClient.Core`** (net10.0, no Windows deps) is reused by all three clients; `DevicesView` was
  decoupled from the agent broker via a forward delegate, so either transport drives the same view.
- New CI jobs build the Linux `.deb` and the Windows Lite `.exe` and attach them to tagged releases.
- .NET 10, EF Core 9 + Pomelo (MariaDB). **One new column since 1.7.0: `Users.KeylessOperator`** (the
  keyless-operator flag). Fresh installs get it from `schema.sql`; upgrading from 1.7.0 needs a one-liner:
  `ALTER TABLE Users ADD COLUMN KeylessOperator tinyint(1) NOT NULL DEFAULT 0`. The IP-based lockout reuses
  the existing `Devices` lockout columns, so there is no `Devices` change.

---

## What's New in 1.7.0

1.7.0 is a big round focused on **reaching devices on locked-down networks** and **moving files**,
plus independent on-device privacy controls. Highlights since 1.6.0:

**File transfer (new)**
- A dedicated, Total Commander-style **two-pane file manager**: the operator's local PC on the left,
  the remote device on the right, each with a drive selector and a file list.
- Full operations with multi-select: **copy both ways, new folder, delete, rename** — with a live
  per-file progress bar and a **Cancel** button (a cancelled transfer cleans up its partial file).
- It rides the same SSH reverse tunnel as VNC, so it inherits the transport and works behind
  DPI/Cloudflare **over WSS**. The remote pane opens at the signed-in user's home folder.
- Gated by the existing consent model plus a **per-session token**, loopback-only on the device, and
  every operation is audited. Available to admins from the device right-click menu.

**Connectivity: everything on 443**
- **Per-device bastion transport**: `auto`, `443 (sslh)`, `22 (SSH)`, or `443 (WSS)`, pushed to the
  device and applied without a reinstall. `auto` tries 443 first and falls back to WSS. A BETA-channel
  tab exposes the selector, and the About page shows the active transport.
- **SSH-over-WebSocket (`wss443`)**: the reverse tunnel is wrapped in a WebSocket to the server's
  `/ssh` endpoint, so remote access keeps working through DPI, proxies, and Cloudflare-style 443-only paths.
- **443 multiplexing via the nginx stream module** (TLS → the HTTPS app, SSH → sshd), with the **real
  client IP preserved** end-to-end (PROXY protocol + real_ip), replacing the previous muxer that hid it.
- Public IPs now show a cached **reverse-DNS name** ("name (ip)") in the device list and telemetry,
  flagged red on carrier-NAT addresses. Telemetry also shows the live connect path, e.g.
  `WSS <-> Bastion <-> WSS`.

**On-device privacy controls**
- The local lock now covers **VNC and file transfer independently**: a person at the machine can
  disable remote access, file transfer, or both (via UAC). Neither can be re-enabled remotely.

**Fleet & reliability**
- Non-blocking agent self-update and an auto-converge circuit breaker.
- A command-expiry watcher that no longer expires still-queued commands, so **offline devices keep
  their pending-update indicator** and update when they reconnect.
- Auto-sizing device-list columns and assorted UI polish.

**Under the hood**
- .NET 10, EF Core 9 + Pomelo (MariaDB). Two new `Devices` columns since 1.6.0 (`BastionTransport`,
  `PublicIpReverse`); fresh installs get them from `schema.sql`.

---

## What's New in 1.6.0

This release consolidates a large round of fleet, security, and UI work since the 1.5 line, and
unifies the database schema into a single baseline migration.

**Remote sessions**
- Two operators can share one machine over a single VNC tunnel (the server runs AlwaysShared).
- A session side panel pinned next to the viewer: an editable device note on top, live-refreshing
  telemetry below. Three layouts: 80/20 split, 100/20 background, or off.
- Per-operator, roaming viewer preferences (stored on the account): scale (defaults to fit-to-window)
  and colour depth, including a 256-colour fast mode.

**Security & access**
- Device trust ("remember this device"): skip TOTP for 90 days on a trusted machine; the password is
  always required. Admins can list and revoke a user's trusted devices.
- Consent model simplified to a single "consent required" switch, with correct detection of the
  signed-in session over RDP.
- Availability prompt ("Is your machine free now?") before connecting, with a timed wait.

**Fleet & updates**
- Auto-converge: an uploaded package becomes the channel's target version, so devices enrolled or
  approved after a rollout still update; components update one at a time per device in a safe order.
- Channels view: rollout indicator plus a sortable device component-versions table that auto-refreshes;
  telemetry interval lowered to one minute.
- Hardware telemetry: manufacturer, model, and serial number (SMBIOS, with OEM-placeholder handling).
- **Server self-update from the console** (Server settings → Server update): upload a `RemoteServer`
  tar.gz and an optional schema `upgrade.sql`, then update or roll back. A privileged systemd helper
  takes a full backup (binaries + DB dump) first, applies the upgrade, swaps the build, health-checks,
  and **auto-rolls-back on failure**. Needs a one-time helper install on the server box; the server
  process itself never gets sudo (it only drops a trigger that systemd acts on).

**Admin UI**
- Users tab: delete user, right-click actions, and a tabbed editor (general, password, permissions,
  log, Windows Hello, trusted devices).
- Server settings: owner and support branding plus e-mail sending (SMTP or Microsoft Graph app-only)
  with a test-send button.
- Devices search now matches group names; auto-sizing columns; many layout and polish fixes.

**Under the hood**
- Database schema consolidated into a single 1.6.0 baseline migration and regenerated `schema.sql`.
- .NET 10, EF Core 9 + Pomelo (MariaDB).
