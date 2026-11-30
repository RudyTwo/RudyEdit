# RudyEdit 0.2: File explorer keyboard acceptance test

This supplements the 0.2 Unicode test package and documents a reported Manjaro issue.

**Expected behavior:** When the file explorer has focus, select a folder or file with
the mouse or Up/Down arrows and press **Enter**. The selected folder should open in
the explorer, and the selected file should open in the editor. The "Open selected"
button remains an alternate route.

## Test on Windows 11 and Manjaro

1. Create a disposable folder tree containing `folder-a/inner.txt` and `root.txt`.
2. Launch the **PR #2** RudyEdit development build and navigate the explorer to that directory.
3. Click `folder-a` once to select it. Press **Enter**. Verify the explorer shows its contents.
4. Verify the explorer still has keyboard focus. Use Up/Down to select `inner.txt`, press **Enter**, and confirm the editor displays the correct text.
5. Return to the root directory using **Up**, select `root.txt` with the keyboard, and press **Enter**. Verify the file opens.
6. Confirm the original **Open selected** button still works for both folders and files.
7. With no selected item (for example, an empty folder), pressing Enter should not throw.
8. Verify Enter in the **editor's** command mode still executes a command rather than opening a file.
9. With unsaved changes in the editor, try to open a different file from the explorer. Verify existing protection prevents silent loss of edits.
10. Check that mouse selection and normal Up/Down scrolling in the explorer still work.

Record OS version, GitHub Actions run ID, pass/fail for each item, and logs if any.
These manual checks complement the source-level event-wiring regression tests
and the automated C# suite. No real desktop test is implied until performed.

## Double-click acceptance: Windows 11 and Manjaro

1. Single-click a file: it is selected, but does **not** open.
2. Double-click the file: that exact file opens in the editor.
3. Single-click a folder: it is selected, but does **not** navigate.
4. Double-click the folder: the explorer enters that folder; keyboard focus stays in the explorer.
5. Double-click blank explorer space below entries while another file remains selected: **nothing opens**.
6. Single-click one file, then double-click a different file: the **double-clicked file** opens, not the old selection.
7. Confirm Enter and Open selected still work for both files and folders, including nested directories.
8. With unsaved editor edits, double-click another file and verify no unsaved text is discarded.
9. Verify Up/Down keyboard navigation and mouse scrolling still work after opening a directory.

Record the exact GitHub build run ID and OS version. A passing source assertion alone is not GUI acceptance.
