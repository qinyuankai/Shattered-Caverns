from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]


def read(path):
    return (ROOT / path).read_text(encoding="utf-8-sig")


class SceneTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        config = read("Assets/Settings/GameConfiguration.asset")
        cls.levels = re.findall(r"^  - id: (\S+)", config, re.M)
        cls.paths = re.findall(r"^    scenePath: (\S+)", config, re.M)
        build = read("ProjectSettings/EditorBuildSettings.asset")
        cls.scenes = re.findall(r"- enabled: 1\s+path: (\S+)\s+guid: (\w+)", build)
        cls.entry = re.findall(r"^  (?:mainMenu|levelSelect)ScenePath: (\S+)", config, re.M)

    def test_unique_stable_ids(self):
        self.assertEqual(len(self.levels), 34)
        self.assertEqual(len(set(self.levels)), 34)

    def test_level_sequence(self):
        expected = ["Level0"]
        for season, count in [("Spring", 6), ("Summer", 6), ("Autumn", 9), ("Winter", 11)]:
            expected.extend(f"{season}{i}" for i in range(1, count+1))
        expected.append("WinterAutumn")
        self.assertEqual(self.paths, [f"Assets/Scenes/{name}.unity" for name in expected])

    def test_build_contains_menu_and_levels(self):
        self.assertEqual(self.entry, ["Assets/Scenes/MainMenu.unity", "Assets/Scenes/LevelSelect.unity"])
        self.assertEqual(self.scenes[0][0], self.entry[0])
        self.assertCountEqual([p for p, _ in self.scenes], self.entry + self.paths)

    def test_scene_guids(self):
        self.assertEqual(len(self.scenes), 36)
        self.assertEqual(len({g for _, g in self.scenes}), 36)
        for path, guid in self.scenes:
            with self.subTest(path=path):
                self.assertTrue((ROOT / path).is_file())
                self.assertIn("guid: " + guid, read(path + ".meta").splitlines())
