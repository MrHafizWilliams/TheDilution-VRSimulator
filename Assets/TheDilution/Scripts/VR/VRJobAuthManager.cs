using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using TMPro;
using UnityEngine;

namespace TheDilution.VR
{
    /// <summary>
    /// VR Job ID User Registration & Login Access Manager for The Dilution Cleanroom Simulator.
    /// - Persists registered staff Job IDs + salted SHA-256 PIN hashes in Application.persistentDataPath.
    /// - Pre-seeds Demo account (Job ID: PHARM-001, PIN: 1234, Role: Pharmacist).
    /// - Driven cleanly by 3D VR laser-clickable Access Terminal buttons (works on Meta Quest & PC mouse!).
    /// - Gates machine remote operation until an operator signs in with a valid Job ID.
    /// </summary>
    public class VRJobAuthManager : MonoBehaviour
    {
        [Serializable]
        public class StaffRecord
        {
            public string jobId;
            public string role;
            public string saltHex;
            public string pinHashHex;
        }

        [Serializable]
        private class StaffDatabase
        {
            public List<StaffRecord> users = new List<StaffRecord>();
        }

        [Header("3D Terminal Transforms")]
        public Transform terminalRoot;
        public Vector3 lockedPosition = new Vector3(0f, 1.42f, -1.62f);
        public Vector3 lockedEuler = new Vector3(0f, 0f, 0f);
        public Vector3 dockedPosition = new Vector3(-2.38f, 1.46f, -0.10f);
        public Vector3 dockedEuler = new Vector3(0f, 36f, 0f);
        public GameObject keypadContainer;
        public GameObject sessionContainer;

        [Header("3D Terminal Readouts")]
        public TextMesh modeHeaderText;
        public TextMesh jobIdDisplayText;
        public TextMesh pinDisplayText;
        public TextMesh statusFeedbackText;
        public TextMesh activeSessionText;
        public TMP_Text modeHeaderTmp;
        public TMP_Text jobIdDisplayTmp;
        public TMP_Text pinDisplayTmp;
        public TMP_Text statusFeedbackTmp;
        public TMP_Text activeSessionTmp;

        [Header("Linked Controllers")]
        public AutonomousDilutionController dilutionController;

        public bool IsAuthenticated { get; private set; }
        public string CurrentJobId { get; private set; } = string.Empty;
        public string CurrentRole { get; private set; } = string.Empty;
        public bool IsRegisterMode { get; private set; }

        public event Action<bool> OnAuthStateChanged;

        private string _prefix = "PHARM-";
        private string _jobDigits = "001";
        private string _pinBuffer = "";
        private bool _editingPin = false;
        private string _feedback = "Select prefix/digits or tap DEMO LOGIN";
        private Color _feedbackColor = new Color(0.58f, 0.84f, 0.98f);

        private StaffDatabase _db;
        private string DbFilePath => Path.Combine(Application.persistentDataPath, "thedilution_vr_users.json");

        private void Awake()
        {
            LoadDatabase();
            ApplyLockedVisualsImmediate();
            RefreshTerminalDisplay();
        }

        private void Update()
        {
            if (terminalRoot != null)
            {
                Vector3 targetPos = IsAuthenticated ? dockedPosition : lockedPosition;
                Quaternion targetRot = Quaternion.Euler(IsAuthenticated ? dockedEuler : lockedEuler);
                float t = 1f - Mathf.Exp(-6.5f * Time.deltaTime);
                terminalRoot.position = Vector3.Lerp(terminalRoot.position, targetPos, t);
                terminalRoot.rotation = Quaternion.Slerp(terminalRoot.rotation, targetRot, t);
            }
        }

        public bool HandleTerminalAction(string actionId)
        {
            if (string.IsNullOrEmpty(actionId) || !actionId.StartsWith("auth:"))
                return false;

            string cmd = actionId.Substring("auth:".Length);

            if (cmd == "mode_login")
            {
                IsRegisterMode = false;
                _feedback = "LOGIN MODE • Enter Job ID & PIN";
                _feedbackColor = new Color(0.58f, 0.84f, 0.98f);
            }
            else if (cmd == "mode_register")
            {
                IsRegisterMode = true;
                _jobDigits = "";
                _pinBuffer = "";
                _editingPin = false;
                _feedback = "REGISTER MODE • Choose prefix + digits + PIN";
                _feedbackColor = new Color(0.18f, 0.90f, 0.78f);
            }
            else if (cmd.StartsWith("prefix:"))
            {
                _prefix = cmd.Substring("prefix:".Length);
                _editingPin = false;
                _feedback = $"Prefix set to {_prefix} — enter ID digits";
                _feedbackColor = new Color(0.58f, 0.84f, 0.98f);
            }
            else if (cmd == "field_id")
            {
                _editingPin = false;
                _feedback = "Editing JOB ID digits...";
                _feedbackColor = new Color(0.58f, 0.84f, 0.98f);
            }
            else if (cmd == "field_pin")
            {
                _editingPin = true;
                _feedback = "Editing ACCESS PIN (4-8 digits)...";
                _feedbackColor = new Color(0.58f, 0.84f, 0.98f);
            }
            else if (cmd.StartsWith("digit:"))
            {
                string d = cmd.Substring("digit:".Length);
                if (_editingPin)
                {
                    if (_pinBuffer.Length < 8) _pinBuffer += d;
                }
                else
                {
                    if (_jobDigits.Length < 5) _jobDigits += d;
                }
            }
            else if (cmd == "clear")
            {
                if (_editingPin) _pinBuffer = "";
                else _jobDigits = "";
                _feedback = "Cleared active field";
                _feedbackColor = new Color(0.75f, 0.82f, 0.90f);
            }
            else if (cmd == "demo")
            {
                IsRegisterMode = false;
                _prefix = "PHARM-";
                _jobDigits = "001";
                _pinBuffer = "1234";
                AttemptSubmit();
                return true;
            }
            else if (cmd == "submit")
            {
                AttemptSubmit();
                return true;
            }
            else if (cmd == "logout")
            {
                SignOut();
                return true;
            }

            RefreshTerminalDisplay();
            return true;
        }

        private void AttemptSubmit()
        {
            string fullId = (_prefix + _jobDigits).Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(_jobDigits) || fullId.Length < 4)
            {
                _feedback = "ERROR: Enter Job ID digits first!";
                _feedbackColor = new Color(0.98f, 0.42f, 0.42f);
                RefreshTerminalDisplay();
                return;
            }
            if (_pinBuffer.Length < 4)
            {
                _editingPin = true;
                _feedback = "ERROR: Enter at least 4 PIN digits!";
                _feedbackColor = new Color(0.98f, 0.42f, 0.42f);
                RefreshTerminalDisplay();
                return;
            }

            if (IsRegisterMode)
            {
                if (FindUser(fullId) != null)
                {
                    _feedback = $"ID {fullId} EXISTS — Switch to LOGIN";
                    _feedbackColor = new Color(0.98f, 0.72f, 0.25f);
                    RefreshTerminalDisplay();
                    return;
                }

                string role = InferRoleFromPrefix(_prefix);
                string salt = GenerateSaltHex();
                var rec = new StaffRecord
                {
                    jobId = fullId,
                    role = role,
                    saltHex = salt,
                    pinHashHex = HashPin(_pinBuffer, salt)
                };
                _db.users.Add(rec);
                SaveDatabase();
                CompleteLogin(rec, "REGISTERED & UNLOCKED");
            }
            else
            {
                var rec = FindUser(fullId);
                if (rec == null)
                {
                    _feedback = $"ID {fullId} NOT FOUND — Tap REGISTER";
                    _feedbackColor = new Color(0.98f, 0.42f, 0.42f);
                    RefreshTerminalDisplay();
                    return;
                }
                string candidate = HashPin(_pinBuffer, rec.saltHex);
                if (!string.Equals(candidate, rec.pinHashHex, StringComparison.OrdinalIgnoreCase))
                {
                    _pinBuffer = "";
                    _editingPin = true;
                    _feedback = "INCORRECT PIN — Try again";
                    _feedbackColor = new Color(0.98f, 0.42f, 0.42f);
                    RefreshTerminalDisplay();
                    return;
                }
                CompleteLogin(rec, "ACCESS GRANTED");
            }
        }

        private void CompleteLogin(StaffRecord rec, string banner)
        {
            IsAuthenticated = true;
            CurrentJobId = rec.jobId;
            CurrentRole = rec.role;
            _pinBuffer = "";
            _feedback = $"{banner}: {rec.jobId}";
            _feedbackColor = new Color(0.12f, 0.92f, 0.58f);

            if (keypadContainer != null) keypadContainer.SetActive(false);
            if (sessionContainer != null) sessionContainer.SetActive(true);
            RefreshTerminalDisplay();
            OnAuthStateChanged?.Invoke(true);
            Debug.Log($"[TheDilution VR Auth] {banner}: {CurrentJobId} ({CurrentRole})");
        }

        public void SignOut()
        {
            IsAuthenticated = false;
            CurrentJobId = string.Empty;
            CurrentRole = string.Empty;
            _pinBuffer = "";
            _editingPin = false;
            _feedback = "Signed out — Login with Job ID";
            _feedbackColor = new Color(0.58f, 0.84f, 0.98f);

            if (dilutionController != null)
            {
                dilutionController.RemoteResetToStandby();
            }
            if (keypadContainer != null) keypadContainer.SetActive(true);
            if (sessionContainer != null) sessionContainer.SetActive(false);
            RefreshTerminalDisplay();
            OnAuthStateChanged?.Invoke(false);
        }

        public void NotifyAuthRequired()
        {
            _feedback = "LOCKED: Sign in with Job ID first!";
            _feedbackColor = new Color(0.98f, 0.65f, 0.18f);
            RefreshTerminalDisplay();
        }

        private void ApplyLockedVisualsImmediate()
        {
            if (terminalRoot != null)
            {
                terminalRoot.position = lockedPosition;
                terminalRoot.rotation = Quaternion.Euler(lockedEuler);
            }
            if (keypadContainer != null) keypadContainer.SetActive(true);
            if (sessionContainer != null) sessionContainer.SetActive(false);
        }

        private void RefreshTerminalDisplay()
        {
            string headerStr = IsAuthenticated
                ? "ISO-5 OPERATOR SESSION ACTIVE"
                : (IsRegisterMode ? "REGISTER NEW CLINICAL JOB ID" : "VR CLEANROOM JOB ID LOGIN");
            if (modeHeaderTmp != null) modeHeaderTmp.text = headerStr;
            if (modeHeaderText != null) modeHeaderText.text = headerStr;

            string idMarker = !_editingPin ? " ◄" : "";
            string idStr = $"JOB ID : {_prefix}{_jobDigits}{idMarker}";
            if (jobIdDisplayTmp != null) jobIdDisplayTmp.text = idStr;
            if (jobIdDisplayText != null) jobIdDisplayText.text = idStr;

            string masked = _pinBuffer.Length > 0 ? new string('*', _pinBuffer.Length) : "----";
            string pinMarker = _editingPin ? " ◄" : "";
            string pinStr = $"PIN    : {masked}{pinMarker}";
            if (pinDisplayTmp != null) pinDisplayTmp.text = pinStr;
            if (pinDisplayText != null) pinDisplayText.text = pinStr;

            if (statusFeedbackTmp != null)
            {
                statusFeedbackTmp.text = _feedback;
                statusFeedbackTmp.color = _feedbackColor;
            }
            if (statusFeedbackText != null)
            {
                statusFeedbackText.text = _feedback;
                statusFeedbackText.color = _feedbackColor;
            }

            string sessStr = IsAuthenticated
                ? $"AUTHORIZED OPERATOR\nJOB ID : {CurrentJobId}\nROLE   : {CurrentRole}\nSTATUS : CLEANROOM UNLOCKED"
                : "LOCKED";
            if (activeSessionTmp != null) activeSessionTmp.text = sessStr;
            if (activeSessionText != null) activeSessionText.text = sessStr;
        }

        private const string WebGlDbPrefsKey = "TheDilution_VR_StaffDB_v1";

        private void LoadDatabase()
        {
            _db = new StaffDatabase();
            try
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                string json = PlayerPrefs.GetString(WebGlDbPrefsKey, string.Empty);
                if (!string.IsNullOrEmpty(json))
                {
                    var loaded = JsonUtility.FromJson<StaffDatabase>(json);
                    if (loaded != null && loaded.users != null && loaded.users.Count > 0)
                    {
                        _db = loaded;
                        return;
                    }
                }
#else
                if (File.Exists(DbFilePath))
                {
                    string json = File.ReadAllText(DbFilePath);
                    var loaded = JsonUtility.FromJson<StaffDatabase>(json);
                    if (loaded != null && loaded.users != null && loaded.users.Count > 0)
                    {
                        _db = loaded;
                        return;
                    }
                }
#endif
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[TheDilution VR Auth] Could not load user database: " + ex.Message);
            }

            // Seed default demo user PHARM-001 / PIN 1234
            string salt = GenerateSaltHex();
            _db.users.Add(new StaffRecord
            {
                jobId = "PHARM-001",
                role = "Pharmacist",
                saltHex = salt,
                pinHashHex = HashPin("1234", salt)
            });
            SaveDatabase();
        }

        private void SaveDatabase()
        {
            try
            {
                string json = JsonUtility.ToJson(_db, true);
#if UNITY_WEBGL && !UNITY_EDITOR
                PlayerPrefs.SetString(WebGlDbPrefsKey, json);
                PlayerPrefs.Save();
#else
                File.WriteAllText(DbFilePath, json);
#endif
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[TheDilution VR Auth] Could not save user database: " + ex.Message);
            }
        }

        private StaffRecord FindUser(string jobId)
        {
            if (_db == null || _db.users == null) return null;
            for (int i = 0; i < _db.users.Count; i++)
            {
                if (string.Equals(_db.users[i].jobId, jobId, StringComparison.OrdinalIgnoreCase))
                    return _db.users[i];
            }
            return null;
        }

        private static string InferRoleFromPrefix(string prefix)
        {
            if (prefix.StartsWith("DR")) return "Doctor";
            if (prefix.StartsWith("NURSE")) return "Nurse";
            if (prefix.StartsWith("TECH")) return "Lab Technician";
            return "Pharmacist";
        }

        private static string GenerateSaltHex()
        {
            byte[] bytes = new byte[16];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(bytes);
            }
            return BitConverter.ToString(bytes).Replace("-", "").ToLowerInvariant();
        }

        private static string HashPin(string pin, string saltHex)
        {
            using (var sha = SHA256.Create())
            {
                byte[] input = Encoding.UTF8.GetBytes(saltHex + ":" + pin);
                byte[] hash = sha.ComputeHash(input);
                return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
            }
        }
    }
}
