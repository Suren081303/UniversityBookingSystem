// Mock notifications script used by the static layout
(function(){
  // Simple mock: show a count after 1s
  setTimeout(function(){
    const bell = document.getElementById('notificationBell');
    const count = document.getElementById('notificationCount');
    if(count){ count.style.display='inline-block'; count.textContent = '2'; }
    if(bell){
      bell.addEventListener('click', function(e){
        e.preventDefault();
        alert('Open notifications (demo).');
      });
    }
  }, 800);
})();