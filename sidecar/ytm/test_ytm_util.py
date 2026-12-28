"""Run from sidecar/ytm:  python3 -m unittest test_ytm_util"""
import unittest

from ytm_util import clock, digits, limit_of, video_id


class ClockTests(unittest.TestCase):
    def test_minutes_and_seconds(self):
        self.assertEqual(clock("3:21"), 201)

    def test_hours(self):
        self.assertEqual(clock("1:02:03"), 3723)

    def test_not_a_time_is_zero(self):
        for text in ("", None, "abc", "3", "1:2:3:4", "a:b", "-1:00", "3:2x"):
            self.assertEqual(clock(text), 0, text)

    def test_numbers_are_read_as_text(self):
        self.assertEqual(clock(5), 0)


class ParameterTests(unittest.TestCase):
    def test_a_video_id_has_eleven_characters(self):
        self.assertEqual(video_id({"id": "dQw4w9WgXcQ"}), "dQw4w9WgXcQ")

    def test_anything_else_is_refused(self):
        for value in ("", None, "short", "dQw4w9WgXcQ\n", "dQw4w9WgXcQx", "../../etc/p"):
            with self.assertRaises(ValueError, msg=value):
                video_id({"id": value})

    def test_digits_of_a_count(self):
        self.assertEqual(digits("1,234 songs"), 1234)
        self.assertEqual(digits(None), 0)

    def test_the_limit_stays_in_its_range(self):
        self.assertEqual(limit_of({}, 30, 100), 30)
        self.assertEqual(limit_of({"limit": 0}, 30, 100), 1)
        self.assertEqual(limit_of({"limit": 500}, 30, 100), 100)


if __name__ == "__main__":
    unittest.main()
