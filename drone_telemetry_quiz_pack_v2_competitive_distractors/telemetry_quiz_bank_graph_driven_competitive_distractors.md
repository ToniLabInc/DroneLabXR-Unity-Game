# Graph-driven post-flight telemetry quiz bank — competitive distractors

Synthetic educational scenarios for Pixhawk/ArduPilot drone pilot training. Each question references a graph image in the `graphs/` folder. Version 2.0 uses plausible distractors so students must read the graph and compare telemetry fields.

## Q01 — Battery voltage sag

![Q01 graph](graphs/q01_battery_voltage_sag.png)

**Student task:** Study the graph carefully and choose the interpretation best supported by the telemetry. The distractors are plausible but miss one or more graph clues.

**Question:** At the high-current section of the graph, what is the best interpretation of the voltage behavior?

- A. Normal capacity depletion: the pack is steadily discharging, so the voltage should keep falling even after the load reduces.
- B. The battery is sagging under high load, because voltage drops when current spikes and partially recovers afterward. ✅
- C. A voltage-sensor dropout, because the voltage trace changes rapidly and therefore should be ignored.
- D. A low-battery state only, because the voltage drop proves the battery is nearly empty regardless of current.

**Correct answer:** B. The battery is sagging under high load, because voltage drops when current spikes and partially recovers afterward.

**Explanation:** The important clue is correlation and recovery: voltage falls during the high-current climb and rises again when the load decreases. True capacity depletion would not recover so clearly; a sensor dropout would not normally track current so well.

**Why the wrong answers are tempting:**

- **A:** Tempting because batteries do discharge over time, but the recovery after load reduction points to voltage sag, not simple depletion.
- **C:** Tempting because the voltage change is sharp, but it is synchronized with current demand, which makes it meaningful.
- **D:** Tempting because low voltage can mean low battery, but the graph shows load-dependent sag rather than only low state of charge.

**Telemetry topics:** BAT.Volt, BAT.Curr

## Q02 — Battery reserve

![Q02 graph](graphs/q02_battery_reserve.png)

**Student task:** Study the graph carefully and choose the interpretation best supported by the telemetry. The distractors are plausible but miss one or more graph clues.

**Question:** At minute 11, what should the pilot do based on the remaining battery capacity?

- A. Continue the mission if voltage is still above the low-voltage line, because consumed mAh is only secondary evidence.
- B. Increase return speed aggressively to finish the mission before the reserve is exhausted.
- C. Start recovery: RTL, land, or terminate the mission safely because remaining capacity is at or below the planned reserve. ✅
- D. Keep flying but mark the current sensor for calibration later, because the reserve line is advisory only.

**Correct answer:** C. Start recovery: RTL, land, or terminate the mission safely because remaining capacity is at or below the planned reserve.

**Explanation:** The graph shows remaining capacity approaching or passing the reserve threshold. Even if voltage still looks acceptable, reserve planning is intended to prevent a late-flight emergency, especially under load or during return.

**Why the wrong answers are tempting:**

- **A:** Tempting because voltage is important, but capacity reserve is also a safety limit and should not be ignored.
- **B:** Tempting because it tries to get home faster, but aggressive flight can increase current draw and worsen sag.
- **D:** Tempting if the analyst distrusts capacity estimates, but there is no graph evidence that the sensor is faulty.

**Telemetry topics:** BAT.CurrTot, battery reserve

## Q03 — Battery failsafe threshold

![Q03 graph](graphs/q03_battery_thresholds.png)

**Student task:** Study the graph carefully and choose the interpretation best supported by the telemetry. The distractors are plausible but miss one or more graph clues.

**Question:** What is the most likely system reaction after the voltage remains below the critical threshold?

- A. Only a low-battery warning should be logged; action should wait until the voltage reaches zero or the pack disconnects.
- B. The configured critical battery failsafe action should trigger because voltage remains below the critical threshold. ✅
- C. Only the low threshold matters; crossing the critical threshold does not change the aircraft response.
- D. No battery failsafe should trigger unless current is also above a separate current threshold at the same time.

**Correct answer:** B. The configured critical battery failsafe action should trigger because voltage remains below the critical threshold.

**Explanation:** The critical threshold is crossed and remains below the line long enough to be operationally significant. The correct response depends on configuration, but the graph supports a critical battery failsafe condition.

**Why the wrong answers are tempting:**

- **A:** Tempting if the student thinks voltage warnings are informational only, but battery failsafes are designed to act before total depletion.
- **C:** Tempting because the low threshold appears earlier, but a critical threshold is a separate, more severe condition.
- **D:** Tempting because current affects voltage sag, but voltage/capacity thresholds can independently trigger battery failsafe logic.

**Telemetry topics:** BATT_LOW_VOLT, BATT_CRT_VOLT, battery failsafe

## Q04 — GPS quality

![Q04 graph](graphs/q04_gps_quality.png)

**Student task:** Study the graph carefully and choose the interpretation best supported by the telemetry. The distractors are plausible but miss one or more graph clues.

**Question:** Which time is the best choice to start an autonomous mission?

- A. 10 s, because the first usable fix appears and starting earlier saves mission time.
- B. 40 s, because the satellite count is improving and HDOP is already lower than at startup.
- C. 90 s, because satellite count is high and HDOP is lowest/stable, giving the best GNSS condition shown. ✅
- D. Any time after arming, because GPS quality is only relevant after the aircraft reaches the first waypoint.

**Correct answer:** C. 90 s, because satellite count is high and HDOP is lowest/stable, giving the best GNSS condition shown.

**Explanation:** The best start point is not simply the first fix. The graph shows the strongest combination of many satellites and low HDOP around 90 seconds, which is better evidence for autonomous navigation readiness.

**Why the wrong answers are tempting:**

- **A:** Tempting because it prioritizes speed, but early fixes can still be low quality.
- **B:** Tempting because the trend is improving, but the graph later reaches a stronger and more stable GNSS state.
- **D:** Tempting if the student focuses only on arming, but AUTO mission quality depends heavily on position quality.

**Telemetry topics:** GPS.NSats, GPS.HDop

## Q05 — GPS glitch

![Q05 graph](graphs/q05_gps_glitch.png)

**Student task:** Study the graph carefully and choose the interpretation best supported by the telemetry. The distractors are plausible but miss one or more graph clues.

**Question:** What is the most likely explanation for the spike around 60 seconds?

- A. Temporary GPS degradation/glitch, because lateral error spikes while GNSS quality worsens at the same time. ✅
- B. A wind gust or position-controller overshoot, because the aircraft returns to the path after the deviation.
- C. Normal waypoint corner-cutting, because a path deviation near a mission segment can be expected.
- D. A slow EKF smoothing delay, because GPS position normally lags behind aircraft movement.

**Correct answer:** A. Temporary GPS degradation/glitch, because lateral error spikes while GNSS quality worsens at the same time.

**Explanation:** The key is not just the path deviation; it is the timing. The lateral spike occurs together with worsened GNSS quality, so a GPS degradation/glitch is more likely than normal tracking error or wind alone.

**Why the wrong answers are tempting:**

- **B:** Tempting because wind can cause tracking error, but the coincident GNSS degradation points more strongly to GPS.
- **C:** Tempting if the deviation occurs near a waypoint, but the spike and recovery pattern with GNSS quality change is abnormal.
- **D:** Tempting because filtering causes delay, but a sharp position jump is different from normal lag.

**Telemetry topics:** GPS.HDop, position trace

## Q06 — Attitude divergence

![Q06 graph](graphs/q06_attitude_divergence_roll.png)

**Student task:** Study the graph carefully and choose the interpretation best supported by the telemetry. The distractors are plausible but miss one or more graph clues.

**Question:** What does the graph suggest after about 65 seconds?

- A. The aircraft is no longer following the desired attitude, because actual roll diverges while desired roll remains controlled. ✅
- B. The pilot/autopilot commanded a strong right bank, because actual roll increased sharply.
- C. This is only normal control lag, because actual attitude always follows desired attitude with some delay.
- D. The attitude sensor is simply reversed, because actual roll moves away from zero.

**Correct answer:** A. The aircraft is no longer following the desired attitude, because actual roll diverges while desired roll remains controlled.

**Explanation:** Students must compare desired and actual attitude. A command-driven bank would show desired roll moving with actual roll. Here the separation indicates loss of attitude tracking or control authority, not a normal commanded turn.

**Why the wrong answers are tempting:**

- **B:** Tempting because actual roll is large, but desired roll does not show the same command.
- **C:** Tempting because small delays are normal, but the divergence is too large and persistent to be normal lag.
- **D:** Tempting if one focuses on sign/direction, but the graph does not show a consistent reversal throughout the flight.

**Telemetry topics:** ATT.DesRoll, ATT.Roll

## Q07 — RC input versus response

![Q07 graph](graphs/q07_rcin_vs_roll.png)

**Student task:** Study the graph carefully and choose the interpretation best supported by the telemetry. The distractors are plausible but miss one or more graph clues.

**Question:** Why is the large actual roll unlikely to be caused by pilot stick input?

- A. RCIN roll and desired roll stay near neutral, so the large actual roll is unlikely to come from pilot stick input. ✅
- B. RCIN roll rises first, so the large actual roll is most likely a deliberate pilot command.
- C. The roll is caused by throttle input, because any throttle change directly commands roll angle.
- D. The graph cannot help distinguish pilot command from aircraft response because RCIN and desired roll are unrelated.

**Correct answer:** A. RCIN roll and desired roll stay near neutral, so the large actual roll is unlikely to come from pilot stick input.

**Explanation:** The useful correlation is between pilot input, desired attitude, and actual attitude. If RCIN and desired roll remain neutral while actual roll departs, the graph points away from pilot command and toward response/control problems.

**Why the wrong answers are tempting:**

- **B:** Tempting if the student only looks at actual roll, but the command channels do not support that conclusion.
- **C:** Tempting because throttle changes affect thrust, but they do not directly command roll angle.
- **D:** Tempting if unfamiliar with logs, but RCIN and desired attitude are exactly what help separate command from response.

**Telemetry topics:** RCIN, ATT.DesRoll, ATT.Roll

## Q08 — Vibration clipping

![Q08 graph](graphs/q08_vibration_clipping.png)

**Student task:** Study the graph carefully and choose the interpretation best supported by the telemetry. The distractors are plausible but miss one or more graph clues.

**Question:** What is the strongest warning sign in this graph?

- A. The clipping count starts increasing rapidly, showing the IMU may be exceeding its measurement range. ✅
- B. The average vibration is moderately high, but clipping can be ignored if the aircraft still flies.
- C. Only the peak vibration value matters; clipping is just a counter and has no diagnostic meaning.
- D. The vibration is acceptable because no GPS error is shown on the same graph.

**Correct answer:** A. The clipping count starts increasing rapidly, showing the IMU may be exceeding its measurement range.

**Explanation:** The strongest warning is not just that vibration exists; it is that clipping accumulates. Clipping means accelerometer samples are being clipped, which can harm attitude/altitude estimation.

**Why the wrong answers are tempting:**

- **B:** Tempting because vibration magnitude matters, but clipping is a more severe warning.
- **C:** Tempting if the student treats all fields as simple values, but clipping is specifically a diagnostic counter.
- **D:** Tempting because GPS is another health signal, but vibration/clipping can be dangerous independently of GPS.

**Telemetry topics:** VIBE.VibeZ, VIBE.Clip

## Q09 — Vibration axis diagnosis

![Q09 graph](graphs/q09_vibration_axis_comparison.png)

**Student task:** Study the graph carefully and choose the interpretation best supported by the telemetry. The distractors are plausible but miss one or more graph clues.

**Question:** Which maintenance check fits this axis pattern best?

- A. Check prop tracking, bent blades, and vertical motor play because the Z-axis vibration is dominant. ✅
- B. Focus first on flight-controller side-to-side damping because X and Y vibration dominate the graph.
- C. Replace the compass, because high Z vibration usually indicates magnetic yaw interference.
- D. Assume a sensor fault, because a real airframe problem would affect all three vibration axes equally.

**Correct answer:** A. Check prop tracking, bent blades, and vertical motor play because the Z-axis vibration is dominant.

**Explanation:** The graph requires reading which axis is abnormal. Dominant Z-axis vibration suggests checks related to vertical vibration sources, such as prop tracking, bent blades, or motor vertical play, rather than generic GPS/compass causes.

**Why the wrong answers are tempting:**

- **B:** Tempting because damping is relevant to vibration, but the graph does not show X/Y as the dominant axes.
- **C:** Tempting because yaw issues can appear in logs, but this graph is vibration-axis evidence, not magnetic evidence.
- **D:** Tempting if one expects symmetrical vibration, but real mechanical issues can be axis-specific.

**Telemetry topics:** VIBE.VibeX, VIBE.VibeY, VIBE.VibeZ

## Q10 — ESC imbalance

![Q10 graph](graphs/q10_esc_rpm_current_imbalance.png)

**Student task:** Study the graph carefully and choose the interpretation best supported by the telemetry. The distractors are plausible but miss one or more graph clues.

**Question:** Which ESC/motor should be investigated first?

- A. ESC1, because its RPM is slightly lower than ESC2 and ESC4, even though current and temperature are normal.
- B. ESC2, because it has one of the highest current values, even though its RPM matches the healthy group.
- C. ESC3, because both RPM and current are much lower than the other ESCs during the same phase. ✅
- D. ESC4, because it is slightly warmest, even though RPM and current are consistent with ESC1/ESC2.

**Correct answer:** C. ESC3, because both RPM and current are much lower than the other ESCs during the same phase.

**Explanation:** This question tests comparison across motors, not absolute values. ESC3 is the outlier in both RPM and current, making it the first candidate for motor, ESC, wiring, or propeller investigation.

**Why the wrong answers are tempting:**

- **A:** Tempting because it is lower than two others, but the difference is small compared with ESC3.
- **B:** Tempting because high current can matter, but its RPM/current are still close to the main group.
- **D:** Tempting because temperature matters, but a small temperature difference alone is weaker than ESC3’s RPM/current outlier.

**Telemetry topics:** ESC.RPM, ESC.Curr

## Q11 — ESC overheating trend

![Q11 graph](graphs/q11_esc_temperature_trend.png)

**Student task:** Study the graph carefully and choose the interpretation best supported by the telemetry. The distractors are plausible but miss one or more graph clues.

**Question:** What is the best post-flight recommendation?

- A. Recalibrate only the current sensor, because temperature rise alone cannot indicate a propulsion problem.
- B. Inspect ESC2, its motor, propeller, cooling, and wiring because it heats abnormally compared with the others. ✅
- C. Reduce total payload only, because all ESCs are heating at the same rate.
- D. Continue flying but reduce max throttle, because stable RPM proves the ESC is healthy.

**Correct answer:** B. Inspect ESC2, its motor, propeller, cooling, and wiring because it heats abnormally compared with the others.

**Explanation:** The graph should be interpreted comparatively. One ESC heating much faster than the others suggests a localized issue: cooling, wiring resistance, motor friction, propeller damage, ESC health, or abnormal loading.

**Why the wrong answers are tempting:**

- **A:** Tempting because current calibration can matter, but the graph shows a temperature trend problem, not only current offset.
- **C:** Tempting because payload affects all motors, but this graph shows one ESC diverging, not a uniform load increase.
- **D:** Tempting because RPM stability looks reassuring, but temperature divergence is still a maintenance warning.

**Telemetry topics:** ESC.Temp, ESC.Curr

## Q12 — RC input vs motor output

![Q12 graph](graphs/q12_rcin_vs_rcou.png)

**Student task:** Study the graph carefully and choose the interpretation best supported by the telemetry. The distractors are plausible but miss one or more graph clues.

**Question:** What does the graph show after about 35 seconds?

- A. The pilot increased throttle strongly, because one output channel rises after 35 seconds.
- B. The autopilot commands one motor output much higher while throttle input stays stable, suggesting correction effort or imbalance. ✅
- C. The aircraft is descending intentionally, because all motor outputs decrease together.
- D. A confirmed ESC failure, because output command alone proves the motor did not respond.

**Correct answer:** B. The autopilot commands one motor output much higher while throttle input stays stable, suggesting correction effort or imbalance.

**Explanation:** The student must separate input from output. Stable throttle input with one output channel rising means the controller is demanding extra effort on one motor; output alone does not prove the motor failed, but it flags a control/imbalance investigation.

**Why the wrong answers are tempting:**

- **A:** Tempting because output rises, but RC input does not show a throttle command change.
- **C:** Tempting if looking for global throttle trends, but the graph shows one channel separating, not all decreasing together.
- **D:** Tempting because a high command can accompany failure, but output command is not the same as measured motor response.

**Telemetry topics:** RCIN.C3, RCOU.C1-C4

## Q13 — Motor saturation

![Q13 graph](graphs/q13_motor_saturation_altitude_loss.png)

**Student task:** Study the graph carefully and choose the interpretation best supported by the telemetry. The distractors are plausible but miss one or more graph clues.

**Question:** What is the best interpretation when output is near maximum but altitude falls?

- A. The altitude controller intentionally commanded descent, because output near maximum means the system has spare authority.
- B. The control system is near output saturation and cannot maintain the commanded performance. ✅
- C. The barometer is definitely drifting, because altitude falls even though motor output is high.
- D. This is normal climb behavior, because maximum output always produces a stable climb.

**Correct answer:** B. The control system is near output saturation and cannot maintain the commanded performance.

**Explanation:** When motor output is close to maximum but altitude still falls, the controller is asking for more thrust than the aircraft can effectively provide. That can indicate insufficient thrust margin, overloaded aircraft, weak battery, propeller issue, or motor problem.

**Why the wrong answers are tempting:**

- **A:** Tempting if the student misreads high output as available margin, but high output near maximum means little margin remains.
- **C:** Tempting because altitude sensors can drift, but the graph supports a thrust/control-authority issue first.
- **D:** Tempting because climbs use high output, but falling altitude while saturated is abnormal.

**Telemetry topics:** RCOU, altitude

## Q14 — EKF innovation ratio

![Q14 graph](graphs/q14_ekf_position_innovation_ratio.png)

**Student task:** Study the graph carefully and choose the interpretation best supported by the telemetry. The distractors are plausible but miss one or more graph clues.

**Question:** What does the graph suggest when XKF4.SP rises above 1?

- A. The EKF is more likely rejecting the position measurement as inconsistent because the innovation test ratio exceeds 1. ✅
- B. The EKF trusts GPS more strongly because a higher innovation ratio means higher confidence.
- C. This is harmless unless the ratio is above 2 for the entire flight.
- D. The position solution is perfect because the ratio was below 1 before the spike.

**Correct answer:** A. The EKF is more likely rejecting the position measurement as inconsistent because the innovation test ratio exceeds 1.

**Explanation:** This is a threshold-reading question. The graph crosses the acceptance boundary, so the student should infer that the measurement is inconsistent with the EKF prediction rather than simply better or more confident.

**Why the wrong answers are tempting:**

- **B:** Tempting because higher values often sound better, but for innovation test ratios higher is worse.
- **C:** Tempting because duration matters, but crossing the acceptance boundary is already diagnostic.
- **D:** Tempting because earlier behavior was acceptable, but the spike is the event being analyzed.

**Telemetry topics:** XKF4.SP, EKF innovation

## Q15 — Yaw innovation and current

![Q15 graph](graphs/q15_yaw_innovation_current.png)

**Student task:** Study the graph carefully and choose the interpretation best supported by the telemetry. The distractors are plausible but miss one or more graph clues.

**Question:** What should the analyst check first?

- A. Possible magnetic interference related to high current or power wiring, because yaw innovation spikes with current demand. ✅
- B. Propeller imbalance, because any spike during high throttle must be mechanical vibration.
- C. GPS multipath, because yaw innovation usually follows satellite count rather than current.
- D. Pure PID tuning error, because high current always means the controller gains are too aggressive.

**Correct answer:** A. Possible magnetic interference related to high current or power wiring, because yaw innovation spikes with current demand.

**Explanation:** The graph links yaw innovation spikes to current peaks. That pattern makes current-related magnetic interference a strong first check: compass placement, power wiring, current paths, and magnetic calibration.

**Why the wrong answers are tempting:**

- **B:** Tempting because high throttle can increase vibration, but the plotted field is yaw innovation correlated with current, not vibration.
- **C:** Tempting because GPS can affect navigation, but the timing follows current rather than GNSS quality in this scenario.
- **D:** Tempting because tuning affects control response, but current-linked yaw innovation specifically suggests magnetic/current interaction.

**Telemetry topics:** XKF3.IYAW, BAT.Curr, compass interference

## Q16 — Flight mode timeline

![Q16 graph](graphs/q16_flight_mode_timeline.png)

**Student task:** Study the graph carefully and choose the interpretation best supported by the telemetry. The distractors are plausible but miss one or more graph clues.

**Question:** Why is this graph useful in post-flight analysis?

- A. It shows what control logic was active during each part of the flight, so other telemetry must be interpreted in mode context. ✅
- B. It proves every later mode change was caused by battery failsafe, even without battery evidence.
- C. It mainly evaluates pilot skill; controller behavior is the same in STABILIZE, ALT_HOLD, AUTO, RTL, and LAND.
- D. It is only useful for editing the mission plan and should not affect telemetry diagnosis.

**Correct answer:** A. It shows what control logic was active during each part of the flight, so other telemetry must be interpreted in mode context.

**Explanation:** Mode context changes how telemetry should be interpreted. For example, attitude, altitude, navigation, and failsafe behavior mean different things in manual-assist, altitude-hold, autonomous, return, and landing phases.

**Why the wrong answers are tempting:**

- **B:** Tempting because some mode changes are failsafe-driven, but the timeline alone does not prove the cause.
- **C:** Tempting if modes are treated as labels only, but control behavior changes significantly by mode.
- **D:** Tempting because mission review uses modes, but mode context is also central to telemetry diagnosis.

**Telemetry topics:** MODE

## Q17 — Altitude estimate drift

![Q17 graph](graphs/q17_altitude_drift_vibration.png)

**Student task:** Study the graph carefully and choose the interpretation best supported by the telemetry. The distractors are plausible but miss one or more graph clues.

**Question:** What is the best conclusion from this graph?

- A. Altitude estimation may be unreliable and should be checked with vibration, barometer, and EKF height data. ✅
- B. The aircraft definitely climbed, because estimated altitude is always more reliable than visual observation.
- C. This is purely barometer drift, so vibration and EKF data are not relevant to the diagnosis.
- D. This is purely GPS altitude error, so barometer and inertial data can be ignored.

**Correct answer:** A. Altitude estimation may be unreliable and should be checked with vibration, barometer, and EKF height data.

**Explanation:** The graph suggests disagreement between expected physical behavior and estimated altitude. The correct analysis is to investigate the estimation chain, not immediately trust one signal or blame one sensor without correlation.

**Why the wrong answers are tempting:**

- **B:** Tempting if the student blindly trusts the estimate, but post-analysis requires cross-checking sensors and observations.
- **C:** Tempting because barometers can drift, but vibration and EKF height innovations can also explain altitude-estimate problems.
- **D:** Tempting because GPS altitude can be noisy, but the graph does not justify ignoring barometer/inertial evidence.

**Telemetry topics:** altitude, VIBE, EKF

## Q18 — Logging health

![Q18 graph](graphs/q18_logging_health.png)

**Student task:** Study the graph carefully and choose the interpretation best supported by the telemetry. The distractors are plausible but miss one or more graph clues.

**Question:** What should the team check before future flights?

- A. Logging configuration, SD card health, available storage, and board power quality before future flights. ✅
- B. Only increase the logging bitmask, because storage media and power quality cannot affect log completeness.
- C. Rely only on telemetry tlogs, because onboard DataFlash logs are unnecessary for post-flight diagnosis.
- D. Change to AUTO mode before takeoff, because onboard logging only works during autonomous missions.

**Correct answer:** A. Logging configuration, SD card health, available storage, and board power quality before future flights.

**Explanation:** Missing or incomplete logs are a system-readiness issue. A good post-analysis workflow depends on correct logging settings, healthy storage, enough space, and stable flight-controller power.

**Why the wrong answers are tempting:**

- **B:** Tempting because log configuration matters, but it is not the only cause of missing logs.
- **C:** Tempting because telemetry logs are useful, but onboard logs are usually richer for detailed diagnosis.
- **D:** Tempting if mode is confused with logging state, but logging is not limited to AUTO missions.

**Telemetry topics:** DataFlash logs, logging health

## Q19 — Mission energy analysis

![Q19 graph](graphs/q19_current_by_mission_segment.png)

**Student task:** Study the graph carefully and choose the interpretation best supported by the telemetry. The distractors are plausible but miss one or more graph clues.

**Question:** Which mission segment should be optimized first to reduce peak battery stress?

- A. Cruise, because it is the longest segment and therefore dominates total energy use.
- B. Climb, because it has the highest current and therefore creates the highest peak battery stress. ✅
- C. Return, because it happens later when voltage is lower, even though current is moderate.
- D. Takeoff, because it has high current, even though its duration and average current are lower than the climb segment.

**Correct answer:** B. Climb, because it has the highest current and therefore creates the highest peak battery stress.

**Explanation:** The wording asks about peak battery stress, not total energy. Cruise may dominate energy because it lasts longer, but climb has the highest current and is the first segment to optimize for peak electrical stress and voltage sag.

**Why the wrong answers are tempting:**

- **A:** Tempting because duration matters for total energy, but the question asks about peak stress.
- **C:** Tempting because lower late-flight voltage matters, but the current peak is still lower than climb.
- **D:** Tempting because takeoff is demanding, but the climb segment is both higher current and longer in this dataset.

**Telemetry topics:** BAT.Curr, mission segments

## Q20 — Integrated root-cause analysis

![Q20 graph](graphs/q20_combined_root_cause.png)

**Student task:** Study the graph carefully and choose the interpretation best supported by the telemetry. The distractors are plausible but miss one or more graph clues.

**Question:** What is the strongest overall diagnosis from the combined indicators?

- A. Likely propulsion/thrust problem under load, supported by sag, saturated outputs, attitude divergence, and one abnormal ESC/RPM trace. ✅
- B. Battery-only limitation, because voltage sag alone explains all other symptoms without checking propulsion data.
- C. Controller tuning issue only, because saturated outputs and attitude divergence are always gain-setting problems.
- D. GPS/EKF issue only, because navigation error can cause the autopilot to command high motor output.

**Correct answer:** A. Likely propulsion/thrust problem under load, supported by sag, saturated outputs, attitude divergence, and one abnormal ESC/RPM trace.

**Explanation:** This is a correlation question. No single graph line is enough alone, but the combined evidence points to a thrust/propulsion problem under load: battery sag, output saturation, poor attitude tracking, and one abnormal motor/ESC indicator.

**Why the wrong answers are tempting:**

- **B:** Tempting because battery sag is visible, but propulsion data provides additional evidence beyond a battery-only explanation.
- **C:** Tempting because tuning can cause attitude errors, but the abnormal ESC/RPM and load evidence point to hardware/thrust investigation first.
- **D:** Tempting because navigation faults can drive control demand, but the combined motor/ESC and thrust-margin evidence is stronger here.

**Telemetry topics:** BAT, RCOU, ATT, ESC

