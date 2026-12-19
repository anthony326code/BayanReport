// Fills the "specific problem" list based on the chosen problem type.
function setupIssueSelect(typeId, issueId, issues, selectedIssue) {
  var typeSel = document.getElementById(typeId);
  var issueSel = document.getElementById(issueId);
  var selected = selectedIssue;

  function fill() {
    var t = typeSel.value;
    issueSel.innerHTML = '<option value="0">-- Choose the specific problem --</option>';
    issues.filter(function (i) { return String(i.typeId) === t; }).forEach(function (i) {
      var o = document.createElement('option');
      o.value = i.issueId;
      o.textContent = i.name;
      if (String(i.issueId) === String(selected)) { o.selected = true; }
      issueSel.appendChild(o);
    });
    issueSel.disabled = (t === '0' || t === '');
  }

  typeSel.addEventListener('change', function () { selected = 0; fill(); });
  fill();
}

// Shows a preview of the chosen photo.
function setupPhotoPreview(inputId, imgId) {
  var input = document.getElementById(inputId);
  var img = document.getElementById(imgId);
  input.addEventListener('change', function () {
    var file = input.files && input.files[0];
    if (!file) { img.style.display = 'none'; return; }
    if (file.type.indexOf('image/') !== 0) {
      alert('Only image files are accepted.');
      input.value = '';
      img.style.display = 'none';
      return;
    }
    var reader = new FileReader();
    reader.onload = function (e) { img.src = e.target.result; img.style.display = 'block'; };
    reader.readAsDataURL(file);
  });
}
