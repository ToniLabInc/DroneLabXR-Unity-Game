import re

with open('DOCUMENTATION.md', 'r') as f:
    content = f.read()

# 1. First, let's fix the duplicate headings by prepending the parent context
lines = content.split('\n')
new_lines = []
current_parent = ""

for line in lines:
    if line.startswith('### '):
        current_parent = line.replace('### ', '').strip()
        # Remove numbering like "7.1 " from "7.1 Mission 1"
        current_parent = re.sub(r'^[0-9.]+\s*', '', current_parent)
    
    if line.startswith('#### '):
        heading = line.replace('#### ', '').strip()
        if heading in ["Scripts", "Game Flow", "Grading Formula", "Telemetry Keys"]:
            line = f"#### {current_parent} {heading}"
            
    new_lines.append(line)

content = '\n'.join(new_lines)

with open('DOCUMENTATION.md', 'w') as f:
    f.write(content)

print("Duplicate headings fixed.")
