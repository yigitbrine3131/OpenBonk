from pathlib import Path
import unittest


class IOSRunSaveCheckpointTests(unittest.TestCase):
    def test_previous_checkpoint_is_preserved_during_replacement(self):
        source = Path(
            "unity/OpenBonk/Assets/Scripts/Assembly-CSharp/IOSRunSaveManager.cs"
        ).read_text(encoding="utf-8")

        self.assertIn('string tmp = path + ".tmp";', source)
        self.assertIn('string backup = path + ".bak";', source)
        self.assertIn("File.Replace(tmp, path, backup);", source)
        self.assertIn("File.Move(path, backup);", source)
        self.assertIn("File.Move(backup, path);", source)

    def test_managed_controller_imports_match_native_exports(self):
        import re

        managed = Path(
            "unity/OpenBonk/Assets/Scripts/Assembly-CSharp/IOSControllerBridge.cs"
        ).read_text(encoding="utf-8")
        native = Path(
            "unity/OpenBonk/Assets/Plugins/iOS/OpenBonkIOSController.mm"
        ).read_text(encoding="utf-8")

        imports = set(re.findall(
            r'\[DllImport\("__Internal"\)\]\s*private static extern \w+\s+(\w+)\s*\(',
            managed,
        ))
        exports = set(re.findall(
            r'^(?:void|int32_t|int)\s+(OpenBonkIOSController_\w+)\s*\(',
            native,
            re.MULTILINE,
        ))
        self.assertTrue(imports, "no managed native imports found")
        self.assertEqual(imports, exports)

    def test_clearing_run_removes_primary_backup_and_temporary_files(self):
        source = Path(
            "unity/OpenBonk/Assets/Scripts/Assembly-CSharp/IOSRunSaveManager.cs"
        ).read_text(encoding="utf-8")

        self.assertIn('string[] checkpointFiles = { path + ".bak", path + ".tmp", path };', source)
        self.assertIn("foreach (string checkpoint in checkpointFiles)", source)

    def test_continue_is_available_when_only_backup_checkpoint_exists(self):
        source = Path(
            "unity/OpenBonk/Assets/Scripts/Assembly-CSharp/IOSRunSaveManager.cs"
        ).read_text(encoding="utf-8")

        self.assertIn("return File.Exists(path) || File.Exists(path + \".bak\");", source)

    def test_invalid_primary_recovers_last_valid_backup(self):
        source = Path(
            "unity/OpenBonk/Assets/Scripts/Assembly-CSharp/IOSRunSaveManager.cs"
        ).read_text(encoding="utf-8")

        self.assertIn('string backup = path + ".bak";', source)
        self.assertIn("JsonConvert.DeserializeObject<IOSRunSaveData>(backupJson)", source)
        self.assertIn("File.Copy(backup, path, true);", source)

    def test_blocked_backup_slot_does_not_disable_checkpoint_write(self):
        source = Path(
            "unity/OpenBonk/Assets/Scripts/Assembly-CSharp/IOSRunSaveManager.cs"
        ).read_text(encoding="utf-8")

        self.assertIn("if (Directory.Exists(backup))", source)
        self.assertIn("File.Copy(tmp, path, true);", source)
        self.assertIn("File.Delete(tmp);", source)


if __name__ == "__main__":
    unittest.main()
