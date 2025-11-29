// upload-dropzone.js
// Attaches drag/drop and browse behavior to elements rendered by _UploadDropzone partial.
// Expects each drop zone to have a unique id and contain elements: input[type=file], .file-info, button(browse).

(function(){
    function initDropzone(container){
        const dropZone = container;
        const fileInput = container.querySelector('input[type=file]');
        const browseBtn = container.querySelector('button');
        const fileInfo = container.querySelector('.file-info');
        const maxBytesAttr = container.getAttribute('data-max-bytes');
        const maxBytes = maxBytesAttr ? parseInt(maxBytesAttr) : null;

        function setStateOver(on){
            if (on) dropZone.classList.add('dragover'); else dropZone.classList.remove('dragover');
        }

        if (browseBtn) browseBtn.addEventListener('click', () => fileInput.click());
        dropZone.addEventListener('click', (e) => {
            // avoid triggering when clicking internal controls
            if (e.target === browseBtn) return;
            fileInput.click();
        });

        ['dragenter','dragover'].forEach(evt => {
            dropZone.addEventListener(evt, (e) => { e.preventDefault(); e.stopPropagation(); setStateOver(true); });
        });
        ['dragleave','drop'].forEach(evt => {
            dropZone.addEventListener(evt, (e) => { e.preventDefault(); e.stopPropagation(); setStateOver(false); });
        });

        dropZone.addEventListener('drop', (e) => {
            const files = e.dataTransfer.files;
            if (files && files.length) { fileInput.files = files; renderFile(files[0]); }
        });

        fileInput.addEventListener('change', (e) => { if (fileInput.files && fileInput.files.length) renderFile(fileInput.files[0]); });

        function renderFile(file){
            fileInfo.innerHTML = '';

            const name = document.createElement('div'); name.className = 'fw-semibold'; name.textContent = file.name + ' (' + file.size + ' bytes)';
            fileInfo.appendChild(name);

            if (file.type && file.type.startsWith('image/')){
                const img = document.createElement('img'); img.alt = file.name; fileInfo.appendChild(img);
                const reader = new FileReader(); reader.onload = function(ev){ img.src = ev.target.result; }; reader.readAsDataURL(file);
            }

            if (maxBytes !== null && file.size > parseInt(maxBytes)){
                const warn = document.createElement('div'); warn.className = 'warning'; warn.textContent = 'File exceeds maximum allowed size.'; fileInfo.appendChild(warn);
            } else {
                const ok = document.createElement('div'); ok.className = 'ok'; ok.textContent = 'File ready to upload.'; fileInfo.appendChild(ok);
            }
        }
    }

    // initialize all dropzones on DOM ready
    document.addEventListener('DOMContentLoaded', function(){
        document.querySelectorAll('.upload-dropzone').forEach(d => initDropzone(d));
    });
})();
