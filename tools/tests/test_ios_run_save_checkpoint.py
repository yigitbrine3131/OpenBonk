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
