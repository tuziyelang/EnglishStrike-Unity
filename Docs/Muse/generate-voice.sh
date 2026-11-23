#!/bin/bash
# Generate Toby's voice lines for English Strike
# 26 phrases from Join in Grade 3 (Welcome Unit + Unit 1)
# Requires: /opt/hatch/bin/tts (Meta Shortwave TTS)
# Output: WAV files ready for Unity (Assets/EnglishStrike/Audio/Voice/)

set -e
OUTPUT_DIR="${1:-./Voice}"
mkdir -p "$OUTPUT_DIR"

declare -A PHRASES=(
  ["hello"]="Hello!"
  ["morning"]="Good morning!"
  ["morning_short"]="Morning!"
  ["afternoon"]="Good afternoon!"
  ["goodbye"]="Goodbye!"
  ["bye"]="Bye!"
  ["how_are_you"]="How are you today?"
  ["fine"]="I'm fine."
  ["ok"]="I'm OK."
  ["name_question"]="What's your name?"
  ["i_am_toby"]="I'm Toby."
  ["name_tutu"]="My name is Tutu."
  ["nice_to_meet"]="Nice to meet you!"
  ["nice_to_meet_too"]="Nice to meet you, too!"
  ["this_is_peck"]="This is Peck."
  ["english_is_easy"]="English is easy."
  ["come_on_join"]="Come on and join in."
  ["lets_begin"]="Let's begin."
  ["are_you_ready"]="Are you ready, kids?"
  ["yeah"]="Yeah!"
  ["ok_join_in"]="OK. Join in."
  ["hello_peck"]="Hello, Peck!"
  ["goodbye_peck"]="Goodbye, Peck!"
  ["good_morning_peck"]="Good morning, Peck!"
  ["good_night_peck"]="Good night, Peck!"
  ["happy_birthday_peck"]="Happy birthday, Peck!"
)

VOICE="avocado_v2:MAI_03"  # Helio - friendly, clear

for id in "${!PHRASES[@]}"; do
  echo "Generating: $id"
  echo "${PHRASES[$id]}" | /opt/hatch/bin/tts speak \
    --output "$OUTPUT_DIR/${id}.wav" \
    --format wav \
    --text-stdin \
    --voice "$VOICE" \
    --language en
done

echo "Done! 26 voice files in $OUTPUT_DIR"
