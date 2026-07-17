import re

with open('DOCUMENTATION.md', 'r') as f:
    lines = f.readlines()

new_lines = []
in_toc = False

for line in lines:
    if line.strip() == '## Table of Contents':
        in_toc = True
        new_lines.append('## Table of Contents\n\n<!-- toc -->\n\n<!-- tocstop -->\n')
        continue
    
    if in_toc:
        # Assuming TOC ends before the next '## ' or '---'
        if line.startswith('## 1. Project Overview') or line.startswith('---'):
            if line.startswith('## 1. Project Overview'):
                in_toc = False
                new_lines.append(line)
        continue
        
    if not in_toc:
        new_lines.append(line)

with open('DOCUMENTATION.md', 'w') as f:
    f.writelines(new_lines)

print("TOC markers added.")
