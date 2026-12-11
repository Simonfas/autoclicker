# Website documentation build

GitHub Pages publishes the generated site, not a second hand-maintained copy of Markdown. The source files are listed in `tools/build-website.py`. Each push to main runs the Pages workflow; it reads the Markdown from that exact commit, generates English and Danish navigation around the same original document, copies referenced local images and CSVs, and rewrites links to other documentation pages. Source links point to the exact Git revision. Danish navigation does not imply the original English Markdown was translated.

To preview the complete site locally from the repository root with Python 3.10+:

```sh
python -m pip install -r tools/website-requirements.txt
python tools/build-website.py --output .site-preview
python -m http.server 8000 --directory .site-preview
```

Open http://localhost:8000/. The output folder is disposable; do not commit generated copies of documentation. A raw checkout of website/ alone does not include generated documentation pages. Use the build command for an offline website bundle.
