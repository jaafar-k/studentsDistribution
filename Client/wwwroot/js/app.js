function makeDraggable() {

    var dragSrcEl = null;

    function handleDragStart(e) {
        this.style.opacity = '0.4';

        dragSrcEl = this;

        e.dataTransfer.effectAllowed = 'move';
        e.dataTransfer.setData('text/html', this.innerHTML);
    }

    function handleDragOver(e) {
        if (e.preventDefault) {
            e.preventDefault();
        }

        e.dataTransfer.dropEffect = 'move';

        return false;
    }

    function handleDragEnter(e) {
        this.classList.add('over');
    }

    function handleDragLeave(e) {
        this.classList.remove('over');
    }

    function handleDrop(e) {
        if (e.stopPropagation) {
            e.stopPropagation(); // stops the browser from redirecting.
        }

        if (dragSrcEl != this) {
            console.log("before: src: " + dragSrcEl.innerHTML + " this:" + this.innerHTML)

            dragSrcEl.innerHTML = this.innerHTML;
            this.innerHTML = e.dataTransfer.getData('text/html');

            console.log("after: src" + dragSrcEl.innerHTML + " this:" + this.innerHTML + " dataTransfer:" + e.dataTransfer.getData('text/html'))

        }

        return false;
    }

    function handleDragEnd(e) {
        this.style.opacity = '1';

        items.forEach(function (item) {
            item.classList.remove('over');
        });
    }


    let items = document.querySelectorAll('.container .box');
    items.forEach(function (item) {
        item.addEventListener('dragstart', handleDragStart, false);
        item.addEventListener('dragenter', handleDragEnter, false);
        item.addEventListener('dragover', handleDragOver, false);
        item.addEventListener('dragleave', handleDragLeave, false);
        item.addEventListener('drop', handleDrop, false);
        item.addEventListener('dragend', handleDragEnd, false);
    });
}
function printDiv() {
    var divContents = document.getElementById("PrintDiv").innerHTML;
    var a = window.open('', '', 'height=500, width=500');
    a.document.write('<html>');
    a.document.write('<link href="../../css/bootstrap/bootstrap.min.css" rel="stylesheet" />');
    a.document.write('<link href="../../css/app.css" rel="stylesheet" />');

    a.document.write('<body class="container"> <br>');
    a.document.write(divContents);
    a.document.write('<script src="../../js/app.js"></script>');
    a.document.write('<script>document.onload=makeDraggable()</script>');
    a.document.write('</body></html>');
}


// export file download

async function downloadFileFromStream(fileName, contentStreamReference) {
    const arrayBuffer = await contentStreamReference.arrayBuffer();
    const blob = new Blob([arrayBuffer]);
    const url = URL.createObjectURL(blob);

    triggerFileDownload(fileName, url);

    URL.revokeObjectURL(url);
}

function triggerFileDownload(fileName, url) {
    const anchorElement = document.createElement('a');
    anchorElement.href = url;
    console.log("url: " + anchorElement.href);
    anchorElement.download = fileName ?? '';
    anchorElement.click();
    anchorElement.remove();
}