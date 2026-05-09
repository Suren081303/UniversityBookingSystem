// Minimal JS to handle year fill, theme toggle and simple interactions
(function(){
  // Fill current years
  const yrs = document.querySelectorAll('#year, #year2, #year3');
  yrs.forEach(n=>{ if(n) n.textContent = new Date().getFullYear(); });

  // Theme toggle using data-theme on body
  document.addEventListener('click', function(e){
    if(e.target && e.target.id === 'themeToggle'){
      const body = document.body;
      const cur = body.getAttribute('data-theme') || 'light';
      const next = cur === 'light' ? 'dark' : 'light';
      body.setAttribute('data-theme', next);
      localStorage.setItem('metaclass-theme', next);
      e.preventDefault();
    }
  });

  // Apply stored theme
  const stored = localStorage.getItem('metaclass-theme');
  if(stored) document.body.setAttribute('data-theme', stored);

})();