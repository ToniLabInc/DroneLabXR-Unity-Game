# Preview — first 3 revised graph questions

## Q01 — Battery voltage sag

![Q01 graph](graphs/q01_battery_voltage_sag.png)

**Question:** At the high-current section of the graph, what is the best interpretation of the voltage behavior?

- A. Normal capacity depletion: the pack is steadily discharging, so the voltage should keep falling even after the load reduces.
- B. The battery is sagging under high load, because voltage drops when current spikes and partially recovers afterward. ✅
- C. A voltage-sensor dropout, because the voltage trace changes rapidly and therefore should be ignored.
- D. A low-battery state only, because the voltage drop proves the battery is nearly empty regardless of current.

**Explanation:** The important clue is correlation and recovery: voltage falls during the high-current climb and rises again when the load decreases. True capacity depletion would not recover so clearly; a sensor dropout would not normally track current so well.

## Q02 — Battery reserve

![Q02 graph](graphs/q02_battery_reserve.png)

**Question:** At minute 11, what should the pilot do based on the remaining battery capacity?

- A. Continue the mission if voltage is still above the low-voltage line, because consumed mAh is only secondary evidence.
- B. Increase return speed aggressively to finish the mission before the reserve is exhausted.
- C. Start recovery: RTL, land, or terminate the mission safely because remaining capacity is at or below the planned reserve. ✅
- D. Keep flying but mark the current sensor for calibration later, because the reserve line is advisory only.

**Explanation:** The graph shows remaining capacity approaching or passing the reserve threshold. Even if voltage still looks acceptable, reserve planning is intended to prevent a late-flight emergency, especially under load or during return.

## Q03 — Battery failsafe threshold

![Q03 graph](graphs/q03_battery_thresholds.png)

**Question:** What is the most likely system reaction after the voltage remains below the critical threshold?

- A. Only a low-battery warning should be logged; action should wait until the voltage reaches zero or the pack disconnects.
- B. The configured critical battery failsafe action should trigger because voltage remains below the critical threshold. ✅
- C. Only the low threshold matters; crossing the critical threshold does not change the aircraft response.
- D. No battery failsafe should trigger unless current is also above a separate current threshold at the same time.

**Explanation:** The critical threshold is crossed and remains below the line long enough to be operationally significant. The correct response depends on configuration, but the graph supports a critical battery failsafe condition.

